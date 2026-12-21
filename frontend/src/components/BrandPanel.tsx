import { GrainPanelBackground } from './ui/GrainPanelBackground';

export function BrandPanel({ emblemSrc, administration, title, description }: {
  emblemSrc: string;
  administration: string;
  title: string;
  description: string;
}) {
  return (
    <aside className="brand-panel" aria-label={title}>
      <GrainPanelBackground />
      <div className="emblem-stage">
        <img className="church-emblem" src={emblemSrc} alt={title} />
      </div>
      <div className="brand-panel-text relative z-10">
        <p className="text-xs font-semibold tracking-[0.17em] text-[#E5C77C]">{administration}</p>
        <h2 className="mt-2 text-2xl font-semibold leading-tight tracking-[-0.035em] text-white lg:text-[30px]">{title}</h2>
        <p className="mt-2 max-w-md text-sm leading-[1.6] text-[#D8D2C0]">{description}</p>
      </div>
    </aside>
  );
}
