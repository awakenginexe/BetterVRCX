import { computed, onScopeDispose, ref, watchEffect } from 'vue';
import { useDocumentVisibility, useIdle } from '@vueuse/core';
import { useAppFocus } from './useAppFocus';

// Decorative motion stops after this long without input, so an untouched app costs no GPU.
const MOTION_IDLE_MS = 60_000;

// Visible and recently used; stays true where useAppMotion never runs (e.g. the VR overlay).
const appAwake = ref(true);

/** True while decorative animation may play: focused, visible and not idle. */
export function useMotionActive() {
    const { isAppFocused } = useAppFocus();
    return computed(() => isAppFocused.value && appAwake.value);
}

export function useAppMotion() {
    if (typeof document === 'undefined') return;
    const root = document.documentElement;
    const previous = root.getAttribute('data-bv-motion');
    const { isAppFocused } = useAppFocus();
    const visibility = useDocumentVisibility();
    const { idle } = useIdle(MOTION_IDLE_MS);

    watchEffect(() => {
        appAwake.value = visibility.value === 'visible' && !idle.value;
        root.dataset.bvMotion =
            isAppFocused.value && appAwake.value ? 'active' : 'paused';
    });
    onScopeDispose(() => {
        appAwake.value = true;
        if (previous === null) root.removeAttribute('data-bv-motion');
        else root.setAttribute('data-bv-motion', previous);
    });
}
