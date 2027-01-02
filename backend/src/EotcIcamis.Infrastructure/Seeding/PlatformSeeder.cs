using EotcIcamis.Core.Abstractions;
using EotcIcamis.Core.Access;
using EotcIcamis.Identity.Domain;
using EotcIcamis.Infrastructure.Persistence;
using EotcIcamis.Organization.Domain;
using EotcIcamis.ParishRegistry.Domain;
using EotcIcamis.Workflow.Domain;
using Microsoft.EntityFrameworkCore;

namespace EotcIcamis.Infrastructure.Seeding;

/// <summary>
/// Idempotent seeding: the global permission catalogue, the per-church role catalogue of Blueprint
/// section 5.5, and a demo parish that can be logged into immediately after a fresh migration.
/// Every step reads with <c>IgnoreQueryFilters</c> and constrains by an explicit church id, because
/// seeding runs without an authenticated request and therefore without an ambient church boundary.
/// </summary>
public sealed class PlatformSeeder
{
    public const string DemoChurchCode = "DEMO";
    public const string DemoAdminUserName = "admin";
    public const string DemoAdminPassword = "Admin@12345";

    /// <summary>Code of the seeded parish membership approval definition.</summary>
    public const string MembershipWorkflowCode = "PARISH-MEMBERSHIP";

    private readonly OrganizationDbContext _organization;
    private readonly IdentityDbContext _identity;
    private readonly WorkflowDbContext _workflow;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IClock _clock;

    public PlatformSeeder(
        OrganizationDbContext organization,
        IdentityDbContext identity,
        WorkflowDbContext workflow,
        IPasswordHasher passwordHasher,
        IClock clock)
    {
        _organization = organization;
        _identity = identity;
        _workflow = workflow;
        _passwordHasher = passwordHasher;
        _clock = clock;
    }

    /// <summary>
    /// Ensures every module, page, action and permission of <see cref="CatalogueDefinition"/> exists.
    /// The catalogue is shared by all churches; only the role bindings are per church.
    /// </summary>
    public async Task EnsureCatalogueAsync(CancellationToken cancellationToken = default)
    {
        var modules = await _identity.Modules.ToListAsync(cancellationToken);
        var moduleByCode = modules.ToDictionary(module => module.Code, StringComparer.OrdinalIgnoreCase);

        var moduleOrder = 0;
        foreach (var (code, name, isEnabledByDefault) in CatalogueDefinition.Modules)
        {
            if (!moduleByCode.ContainsKey(code))
            {
                _identity.Modules.Add(new Module
                {
                    Code = code,
                    Name = name,
                    SortOrder = moduleOrder,
                    IsEnabledByDefault = isEnabledByDefault,
                });
            }

            moduleOrder++;
        }

        await _identity.SaveChangesAsync(cancellationToken);

        var pages = await _identity.Pages.ToListAsync(cancellationToken);
        var pageByCode = pages.ToDictionary(page => page.Code, StringComparer.OrdinalIgnoreCase);

        var pageOrder = 0;
        foreach (var (code, (name, moduleCode)) in CatalogueDefinition.Pages)
        {
            // A page must name a module that exists in the catalogue, otherwise the module-to-page
            // grouping is broken and the module-enabled rule can never resolve the page's module.
            if (!CatalogueDefinition.KnownModuleCodes.Contains(moduleCode))
            {
                throw new InvalidOperationException(
                    $"Page '{code}' names module '{moduleCode}', which is not in the module catalogue.");
            }

            if (!pageByCode.ContainsKey(code))
            {
                var page = new Page { Code = code, Name = name, ModuleCode = moduleCode, SortOrder = pageOrder };
                _identity.Pages.Add(page);
                pageByCode[code] = page;
            }

            pageOrder++;
        }

        await _identity.SaveChangesAsync(cancellationToken);

        var actions = await _identity.Actions.ToListAsync(cancellationToken);
        var actionByCode = actions.ToDictionary(action => action.Code, StringComparer.OrdinalIgnoreCase);

        var actionOrder = 0;
        foreach (var (action, name) in CatalogueDefinition.Actions)
        {
            var code = action.ToString();
            if (!actionByCode.ContainsKey(code))
            {
                var entity = new AppAction { Code = code, Name = name, SortOrder = actionOrder };
                _identity.Actions.Add(entity);
                actionByCode[code] = entity;
            }

            actionOrder++;
        }

        await _identity.SaveChangesAsync(cancellationToken);

        var permissions = await _identity.Permissions.ToListAsync(cancellationToken);
        var existingPairs = permissions.Select(permission => (permission.PageId, permission.ActionId)).ToHashSet();

        foreach (var (pageCode, pageActions) in CatalogueDefinition.PageActions)
        {
            if (!pageByCode.TryGetValue(pageCode, out var page))
            {
                continue;
            }

            foreach (var action in pageActions)
            {
                if (!actionByCode.TryGetValue(action.ToString(), out var actionEntity))
                {
                    continue;
                }

                if (existingPairs.Add((page.Id, actionEntity.Id)))
                {
                    _identity.Permissions.Add(new Permission { PageId = page.Id, ActionId = actionEntity.Id });
                }
            }
        }

        await _identity.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Seeds the role catalogue for one church and binds each role's permissions.</summary>
    public async Task EnsureChurchRolesAsync(Guid churchId, CancellationToken cancellationToken = default)
    {
        var roles = await _identity.Roles
            .IgnoreQueryFilters()
            .Where(role => role.ChurchId == churchId)
            .ToListAsync(cancellationToken);
        var roleByCode = roles.ToDictionary(role => role.Code, StringComparer.OrdinalIgnoreCase);

        foreach (var definition in CatalogueDefinition.Roles())
        {
            if (roleByCode.ContainsKey(definition.Code))
            {
                continue;
            }

            var role = new Role
            {
                ChurchId = churchId,
                Code = definition.Code,
                Name = definition.Name,
                Description = definition.Description,
                IsSystem = true,
            };
            _identity.Roles.Add(role);
            roleByCode[definition.Code] = role;
        }

        await _identity.SaveChangesAsync(cancellationToken);

        var permissionIdByKey = await BuildPermissionKeyMapAsync(cancellationToken);

        var bindings = await _identity.RolePermissions
            .IgnoreQueryFilters()
            .Where(binding => binding.ChurchId == churchId)
            .ToListAsync(cancellationToken);
        var existingBindings = bindings.Select(binding => (binding.RoleId, binding.PermissionId)).ToHashSet();

        foreach (var definition in CatalogueDefinition.Roles())
        {
            var role = roleByCode[definition.Code];
            foreach (var key in definition.Permissions)
            {
                if (!permissionIdByKey.TryGetValue(key, out var permissionId)
                    || !existingBindings.Add((role.Id, permissionId)))
                {
                    continue;
                }

                _identity.RolePermissions.Add(new RolePermission
                {
                    ChurchId = churchId,
                    RoleId = role.Id,
                    PermissionId = permissionId,
                });
            }
        }

        await _identity.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Creates the demo church, a small hierarchy of departments, the standard positions and council
    /// committee, enables the Phase 1 modules, seeds the roles and creates the demo administrator.
    /// Returns the church id.
    /// </summary>
    public async Task<Guid> ProvisionDemoChurchAsync(CancellationToken cancellationToken = default)
    {
        await EnsureCatalogueAsync(cancellationToken);

        var church = await _organization.Churches
            .FirstOrDefaultAsync(existing => existing.Code == DemoChurchCode, cancellationToken);
        if (church is null)
        {
            church = new Church { Code = DemoChurchCode, Name = "Demo Parish", NameAm = "ማሳያ ቤተ ክርስቲያን" };
            _organization.Churches.Add(church);
            await _organization.SaveChangesAsync(cancellationToken);
        }

        var churchId = church.Id;

        var parishType = await EnsureOrganizationTypeAsync(
            churchId, "parish", "Parish", isRoot: true, isLeafOnly: false, sortOrder: 1, cancellationToken);
        var departmentType = await EnsureOrganizationTypeAsync(
            churchId, "department", "Department", isRoot: false, isLeafOnly: true, sortOrder: 2, cancellationToken);
        var officeType = await EnsureOrganizationTypeAsync(
            churchId, "office", "Office", isRoot: false, isLeafOnly: false, sortOrder: 3, cancellationToken);

        var units = await _organization.OrganizationUnits
            .IgnoreQueryFilters()
            .Where(unit => unit.ChurchId == churchId)
            .ToListAsync(cancellationToken);

        var rootUnit = units.FirstOrDefault(unit => unit.ParentId is null);
        if (rootUnit is null)
        {
            rootUnit = new OrganizationUnit
            {
                ChurchId = churchId,
                OrganizationTypeId = parishType.Id,
                Code = "PARISH",
                Name = "Demo Parish",
                SortOrder = 1,
            };
            _organization.OrganizationUnits.Add(rootUnit);
            await _organization.SaveChangesAsync(cancellationToken);
        }

        var office = units.FirstOrDefault(unit => unit.Code == "PSAC-OFFICE");
        if (office is null)
        {
            office = new OrganizationUnit
            {
                ChurchId = churchId,
                OrganizationTypeId = officeType.Id,
                ParentId = rootUnit.Id,
                Code = "PSAC-OFFICE",
                Name = "Parish Spiritual Administration Council Office",
                NameAm = "የአጥቢያ ቤተ ክርስቲያን ሰበካ መንፈሳዊ ጉባኤ ጽ/ቤት",
                SortOrder = 1,
            };
            _organization.OrganizationUnits.Add(office);
            await _organization.SaveChangesAsync(cancellationToken);
        }
        else if (string.IsNullOrWhiteSpace(office.NameAm))
        {
            office.NameAm = "የአጥቢያ ቤተ ክርስቲያን ሰበካ መንፈሳዊ ጉባኤ ጽ/ቤት";
        }

        var departments = new (string Code, string Name, string NameAm)[]
        {
            ("EVANGELISM", "Evangelism Department", "ስብከተ ወንጌል ክፍል"),
            ("SPIRITUAL-ED", "Spiritual Education Department", "የመንፈሳዊ ትምህርት ክፍል"),
            ("CLERGY", "Clergy Services Department", "የካህናት አገልግሎት ክፍል"),
            ("EDU", "Sunday School Department", "የሰንበት ትምህርት ቤት ክፍል"),
            ("PLANNING", "Planning and Development Department", "የዕቅድ እና ልማት ክፍል"),
            ("CHARITY", "Charity / Social Welfare Department", "የምግባረ ሰናይ /በጎ አድራጎት ክፍል/"),
            ("LEGAL", "Legal Department", "የህግ ክፍል"),
            ("HERITAGE", "Property, Sacred Objects and Heritage Department", "የንብረት፣የንዋየ ቅድሳትና የቅርሳ ቅርስ ክፍል"),
            ("ACCOUNTING", "Accounting Department", "የሒሳብ ክፍል"),
            ("TREASURY", "Treasury", "የገንዘብ ቤት"),
            ("AUDIT", "Audit Department", "የቁጥጥር ክፍል"),
            ("BUILDING", "Building Construction, Maintenance and Renovation Department", "የህንጻ ሥራ ጥገናና እድሳት ክፍል"),
            ("STATISTICS", "Statistics Department", "የአኃዛዊ መረጃ /ስታቲስቲክስ/ ክፍል"),
        };

        foreach (var (code, name, nameAm) in departments)
        {
            var existingDepartment = units.FirstOrDefault(unit => string.Equals(unit.Code, code, StringComparison.OrdinalIgnoreCase));
            if (existingDepartment is not null)
            {
                if (string.IsNullOrWhiteSpace(existingDepartment.NameAm))
                {
                    existingDepartment.NameAm = nameAm;
                }

                continue;
            }

            _organization.OrganizationUnits.Add(new OrganizationUnit
            {
                ChurchId = churchId,
                OrganizationTypeId = departmentType.Id,
                ParentId = office.Id,
                Code = code,
                Name = name,
                NameAm = nameAm,
                SortOrder = 10,
            });
        }

        await _organization.SaveChangesAsync(cancellationToken);

        var positions = await _organization.Positions
            .IgnoreQueryFilters()
            .Where(position => position.ChurchId == churchId)
            .ToListAsync(cancellationToken);

        var positionSeeds = new (string Code, string Name, string NameAm)[]
        {
            ("ADMIN", "Administrator", "አስተዳዳሪ"),
            ("DEPUTY", "Deputy Administrator", "ምክትል"),
            ("SEC", "General Secretary", "ዋና ፀሀፊ"),
        };

        foreach (var (code, name, nameAm) in positionSeeds)
        {
            var existingPosition = positions.FirstOrDefault(position => string.Equals(position.Code, code, StringComparison.OrdinalIgnoreCase));
            if (existingPosition is not null)
            {
                if (existingPosition.OrganizationTypeId == parishType.Id)
                    existingPosition.OrganizationTypeId = officeType.Id;
                if (string.IsNullOrWhiteSpace(existingPosition.NameAm))
                    existingPosition.NameAm = nameAm;
                continue;
            }

            _organization.Positions.Add(new Position
            {
                ChurchId = churchId,
                Code = code,
                Name = name,
                NameAm = nameAm,
                OrganizationTypeId = officeType.Id,
            });
        }

        await _organization.SaveChangesAsync(cancellationToken);

        var committee = await _organization.Committees
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(existing => existing.ChurchId == churchId && existing.Code == "PSAC", cancellationToken);
        if (committee is null)
        {
            committee = new Committee
            {
                ChurchId = churchId,
                Code = "PSAC",
                Name = "Parish Spiritual Administration Council",
                NameAm = "የአጥቢያ ቤተ ክርስቲያን ሰበካ መንፈሳዊ አስተዳደር ጉባኤ",
                OrganizationUnitId = rootUnit.Id,
            };
            _organization.Committees.Add(committee);
            await _organization.SaveChangesAsync(cancellationToken);
        }
        else if (string.IsNullOrWhiteSpace(committee.NameAm))
        {
            committee.NameAm = "የአጥቢያ ቤተ ክርስቲያን ሰበካ መንፈሳዊ አስተዳደር ጉባኤ";
            await _organization.SaveChangesAsync(cancellationToken);
        }

        foreach (var definition in CatalogueDefinition.Modules.Where(module => module.IsEnabledByDefault))
        {
            var moduleCode = definition.Code;
            var enabled = await _organization.ChurchModuleEnablements
                .IgnoreQueryFilters()
                .AnyAsync(module => module.ChurchId == churchId && module.ModuleCode == moduleCode, cancellationToken);
            if (enabled)
            {
                continue;
            }

            _organization.ChurchModuleEnablements.Add(new ChurchModuleEnablement
            {
                ChurchId = churchId,
                ModuleCode = moduleCode,
                IsEnabled = true,
                EnabledAtUtc = _clock.UtcNow,
            });
        }

        await _organization.SaveChangesAsync(cancellationToken);

        await EnsureChurchRolesAsync(churchId, cancellationToken);

        await EnsureParishWorkflowAsync(churchId, cancellationToken);

        var person = await _identity.People
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(existing => existing.ChurchId == churchId && existing.Code == "P-0001", cancellationToken);
        if (person is null)
        {
            person = new Person
            {
                ChurchId = churchId,
                Code = "P-0001",
                FirstName = "Demo",
                FatherName = "Administrator",
                FullName = "Demo Administrator",
            };
            _identity.People.Add(person);
            await _identity.SaveChangesAsync(cancellationToken);
        }

        var normalizedUserName = DemoAdminUserName.ToUpperInvariant();
        var user = await _identity.Users
            .FirstOrDefaultAsync(existing => existing.NormalizedUserName == normalizedUserName, cancellationToken);
        if (user is null)
        {
            user = new User
            {
                UserName = DemoAdminUserName,
                NormalizedUserName = normalizedUserName,
                DisplayName = "Demo Administrator",
                PasswordHash = _passwordHasher.Hash(DemoAdminPassword),
            };
            _identity.Users.Add(user);
            await _identity.SaveChangesAsync(cancellationToken);
        }

        var membership = await _identity.UserChurchMemberships
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(existing => existing.ChurchId == churchId && existing.UserId == user.Id, cancellationToken);
        if (membership is null)
        {
            _identity.UserChurchMemberships.Add(new UserChurchMembership
            {
                ChurchId = churchId,
                UserId = user.Id,
                PersonId = person.Id,
            });
            await _identity.SaveChangesAsync(cancellationToken);
        }

        var administratorRole = await _identity.Roles
            .IgnoreQueryFilters()
            .FirstAsync(role => role.ChurchId == churchId && role.Code == WellKnownRoles.ParishAdministrator, cancellationToken);

        var assignment = await _identity.UserRoleAssignments
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(
                existing => existing.ChurchId == churchId && existing.UserId == user.Id && existing.RoleId == administratorRole.Id,
                cancellationToken);
        if (assignment is null)
        {
            assignment = new UserRoleAssignment
            {
                ChurchId = churchId,
                UserId = user.Id,
                RoleId = administratorRole.Id,
                AssignedAtUtc = _clock.UtcNow,
            };
            _identity.UserRoleAssignments.Add(assignment);
            await _identity.SaveChangesAsync(cancellationToken);

            _identity.ScopeAssignments.Add(new ScopeAssignment
            {
                ChurchId = churchId,
                UserRoleAssignmentId = assignment.Id,
                OrganizationUnitId = rootUnit.Id,
                IncludeDescendants = true,
            });
            await _identity.SaveChangesAsync(cancellationToken);
        }

        var committeeMembership = await _organization.CommitteeMemberships
            .IgnoreQueryFilters()
            .AnyAsync(
                existing => existing.ChurchId == churchId && existing.CommitteeId == committee.Id && existing.PersonId == person.Id,
                cancellationToken);
        if (!committeeMembership)
        {
            _organization.CommitteeMemberships.Add(new CommitteeMembership
            {
                ChurchId = churchId,
                CommitteeId = committee.Id,
                PersonId = person.Id,
                RoleInCommittee = "Member",
                StartDate = DateOnly.FromDateTime(_clock.UtcNow.UtcDateTime),
            });
            await _organization.SaveChangesAsync(cancellationToken);
        }

        return churchId;
    }

    /// <summary>
    /// Seeds the parish membership approval workflow: one definition with a single review stage and
    /// the approval rule that names the eligible approver (Blueprint section 6). A church that keeps
    /// this definition holds every new registration pending until an approver acts; a church that
    /// deactivates it returns to immediate registration. The seeded stage permits self-approval
    /// because the demo parish has a single administrator, so the flow can be exercised end to end;
    /// a real parish edits the stage in the workflow workspace.
    /// </summary>
    private async Task EnsureParishWorkflowAsync(Guid churchId, CancellationToken cancellationToken)
    {
        var exists = await _workflow.WorkflowDefinitions
            .IgnoreQueryFilters()
            .AnyAsync(
                definition => definition.ChurchId == churchId && definition.Code == MembershipWorkflowCode,
                cancellationToken);
        if (exists)
        {
            return;
        }

        var definition = new WorkflowDefinition
        {
            ChurchId = churchId,
            Code = MembershipWorkflowCode,
            Name = "Parish Membership Registration",
            NameAm = "የአጥቢያ አባልነት ምዝገባ",
            Domain = ParishWorkflow.Domain,
            OrganizationUnitId = null,
            Description = "Holds a new parish membership pending until the registry approves it.",
            IsActive = true,
        };
        _workflow.WorkflowDefinitions.Add(definition);
        await _workflow.SaveChangesAsync(cancellationToken);

        _workflow.WorkflowStages.Add(new WorkflowStage
        {
            ChurchId = churchId,
            WorkflowDefinitionId = definition.Id,
            Sequence = 1,
            Code = "REGISTRY-REVIEW",
            Name = "Registry Review",
            NameAm = "የምዝገባ ግምገማ",
            ApprovalMode = ApprovalMode.AnyOne,
            IsFinal = true,
            AllowSelfApproval = true,
            RequireCommentOnReject = true,
            IsActive = true,
        });

        _workflow.ApprovalMatrix.Add(new ApprovalMatrix
        {
            ChurchId = churchId,
            Domain = ParishWorkflow.Domain,
            OrganizationUnitId = null,
            StageSequence = 1,
            EligibleRoleCode = WellKnownRoles.ParishAdministrator,
            Priority = 1,
            IsActive = true,
        });

        await _workflow.SaveChangesAsync(cancellationToken);
    }

    private async Task<OrganizationType> EnsureOrganizationTypeAsync(
        Guid churchId,
        string code,
        string name,
        bool isRoot,
        bool isLeafOnly,
        int sortOrder,
        CancellationToken cancellationToken)
    {
        var existing = await _organization.OrganizationTypes
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(type => type.ChurchId == churchId && type.Code == code, cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var created = new OrganizationType
        {
            ChurchId = churchId,
            Code = code,
            Name = name,
            IsRoot = isRoot,
            IsLeafOnly = isLeafOnly,
            SortOrder = sortOrder,
        };
        _organization.OrganizationTypes.Add(created);
        await _organization.SaveChangesAsync(cancellationToken);
        return created;
    }

    private async Task<Dictionary<string, Guid>> BuildPermissionKeyMapAsync(CancellationToken cancellationToken)
    {
        var pages = await _identity.Pages.ToListAsync(cancellationToken);
        var actions = await _identity.Actions.ToListAsync(cancellationToken);
        var permissions = await _identity.Permissions.ToListAsync(cancellationToken);

        var pageCodeById = pages.ToDictionary(page => page.Id, page => page.Code);
        var actionCodeById = actions.ToDictionary(action => action.Id, action => action.Code);

        var map = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var permission in permissions)
        {
            if (pageCodeById.TryGetValue(permission.PageId, out var pageCode)
                && actionCodeById.TryGetValue(permission.ActionId, out var actionCode))
            {
                map[CatalogueDefinition.Key(pageCode, Enum.Parse<PermissionAction>(actionCode, ignoreCase: true))] =
                    permission.Id;
            }
        }

        return map;
    }
}
