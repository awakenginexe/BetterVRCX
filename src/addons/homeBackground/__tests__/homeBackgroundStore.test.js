import { describe, expect, test, vi } from 'vitest';
import { pickBackgroundPhoto, useHomeBackground } from '../homeBackgroundStore';

describe('pickBackgroundPhoto', () => {
    const now = Date.UTC(2026, 10, 29);
    const newest = 'C:/VRChat/2026-11/VRChat_2026-11-28_20-00-00.000_3840x2160.png';
    const old = 'C:/VRChat/2026-02/VRChat_2026-02-10_03-32-19.140_1920x1080.png';
    const print = 'C:/VRChat/2026-11/VRChat_2026-11-28_21-00-00.000_2048x1440.png';
    const portrait = 'C:/VRChat/2026-11/VRChat_2026-11-28_22-00-00.000_1080x1920.png';

    test('never picks VRChat prints or portrait shots', () => {
        expect(pickBackgroundPhoto([print, portrait], [], now)).toBeNull();
        for (const roll of [0, 0.5, 0.999]) {
            expect(pickBackgroundPhoto([print, old, portrait], [], now, () => roll)).toBe(old);
        }
    });

    test('favors newer photos but still lets old ones through', () => {
        // newest weighs ~1, the 292-day-old photo hits the 0.05 floor.
        expect(pickBackgroundPhoto([newest, old], [], now, () => 0.9)).toBe(newest);
        expect(pickBackgroundPhoto([newest, old], [], now, () => 0.99)).toBe(old);
    });

    test('skips recently shown photos while others remain', () => {
        expect(pickBackgroundPhoto([newest, old], [newest], now, () => 0)).toBe(old);
        expect(pickBackgroundPhoto([newest], [newest], now, () => 0)).toBe(newest);
    });
});

describe('Home Wallpaper photo discovery', () => {
    test('continues to enumerate photos with the existing empty-search native contract', async () => {
        const findScreenshotsBySearch = vi
            .fn()
            .mockResolvedValue(JSON.stringify(['C:/shots/one.png']));
        globalThis.AppApi = {
            FindScreenshotsBySearch: findScreenshotsBySearch
        };

        const result = await useHomeBackground().fetchRandomVRChatPhoto();

        expect(findScreenshotsBySearch).toHaveBeenCalledWith('', 0);
        expect(result).toContain('one.png');
    });
});
