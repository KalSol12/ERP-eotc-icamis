import { GrainGradient } from '@paper-design/shaders-react';
import { useSyncExternalStore } from 'react';

const motionQuery = '(prefers-reduced-motion: reduce)';
function subscribeToMotion(callback: () => void) {
  const query = window.matchMedia(motionQuery);
  query.addEventListener('change', callback);
  return () => query.removeEventListener('change', callback);
}
function prefersReducedMotion() {
  return window.matchMedia(motionQuery).matches;
}

export function GrainPanelBackground() {
  const reducedMotion = useSyncExternalStore(subscribeToMotion, prefersReducedMotion, () => true);

  return (
    <div className="brand-background" aria-hidden="true">
      {!reducedMotion && (
        <GrainGradient
          speed={1}
          scale={1}
          rotation={0}
          offsetX={0}
          offsetY={0}
          softness={0.5}
          intensity={0.5}
          noise={0.25}
          shape="corners"
          frame={2854.5}
          colors={['#FFFFFF', '#8B6914', '#8B6914', '#FFFFFF']}
          colorBack="#00000000"
          className="absolute inset-0 bg-black"
        />
      )}
    </div>
  );
}
