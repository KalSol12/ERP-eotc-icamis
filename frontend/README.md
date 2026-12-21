# EOTC-MS login interface

Run `npm install` and `npm run dev` from this directory. Use `npm run build` for a production build.

## Integration

Import `LoginPage` from `src/components/LoginPage` and include the Tailwind stylesheet and font imports from `src/main.tsx` in your frontend entry point. Pass your application's existing sign-in handler as the `onSignIn` prop. It receives an object with `username` and `password` and may return a promise. The page shows a generic message if the handler rejects. The standalone preview displays a connection notice on submission until a handler is supplied.

The original uploaded artwork is at `public/church-emblem.png`. Replace that file with the original asset of the same name, or pass a different URL through the `emblemSrc` prop. The image is displayed without cropping, with screen blending to blend its dark background into the panel.

