const whatsNewReleases = Object.freeze({
    '2026.12.21': {
        items: [
            { key: 'search', icon: 'search' },
            { key: 'gallery', icon: 'folder-heart' },
            { key: 'alarms', icon: 'refresh-cw' }
        ]
    },
    '2026.12.05': {
        items: [
            { key: 'explore', icon: 'search' },
            { key: 'avatars_queue', icon: 'mouse-pointer-click' },
            { key: 'fixes', icon: 'refresh-cw' }
        ]
    },
    '2026.11.29': {
        items: [
            { key: 'design', icon: 'mouse-pointer-click' },
            { key: 'home_photos', icon: 'folder-heart' },
            { key: 'performance', icon: 'refresh-cw' }
        ]
    },
    '2026.11.05': {
        items: [
            { key: 'friend_details', icon: 'mouse-pointer-click' },
            { key: 'sidebars', icon: 'search' },
            { key: 'security', icon: 'refresh-cw' }
        ]
    },
    '2026.10.31': {
        items: [
            { key: 'sign_in', icon: 'mouse-pointer-click' },
            { key: 'groups', icon: 'search' },
            { key: 'purchases_prints', icon: 'folder-heart' },
            { key: 'reliability_media', icon: 'refresh-cw' }
        ]
    },
    '2026.05.03': {
        items: [
            {
                key: 'quick_search',
                icon: 'search'
            },
            {
                key: 'local_favorite_groups',
                icon: 'folder-heart'
            },
            {
                key: 'auto_status',
                icon: 'refresh-cw'
            },
            {
                key: 'right_click_menus',
                icon: 'mouse-pointer-click'
            }
        ]
    }
});

/**
 * @param {string} version
 * @returns {string}
 */
function normalizeReleaseVersion(version) {
    const normalizedVersion = String(version || '')
        .replace(/^(BetterVRCX|VRCX)\s+/i, '')
        .trim();
    const dateMatch = normalizedVersion.match(/\d{4}\.\d{2}\.\d{2}/);
    if (dateMatch) {
        return dateMatch[0];
    }
    return /^\d{4}\.\d{2}\.\d{2}$/.test(normalizedVersion)
        ? normalizedVersion
        : '';
}

/**
 * @param {string} version
 * @returns {{titleKey: string, subtitleKey: string, items: Array<{key: string, icon: string, titleKey: string, descriptionKey: string}>} | null}
 */
function getWhatsNewRelease(version) {
    const normalizedVersion = normalizeReleaseVersion(version);
    if (!normalizedVersion) {
        return null;
    }
    const release = whatsNewReleases[normalizedVersion];
    if (!release) {
        return null;
    }

    const i18nKey = normalizedVersion.replaceAll('.', '_');
    const baseKey = `onboarding.whatsnew.releases.${i18nKey}`;
    return {
        titleKey: `${baseKey}.title`,
        subtitleKey: `${baseKey}.subtitle`,
        items: release.items.map((item) => ({
            ...item,
            titleKey: `${baseKey}.items.${item.key}.title`,
            descriptionKey: `${baseKey}.items.${item.key}.description`
        }))
    };
}

/**
 * @returns {{titleKey: string, subtitleKey: string, items: Array<{key: string, icon: string, titleKey: string, descriptionKey: string}>} | null}
 */
function getLatestWhatsNewRelease() {
    const versions = Object.keys(whatsNewReleases);
    if (versions.length === 0) {
        return null;
    }
    const latestVersion = versions.sort().at(-1);
    return getWhatsNewRelease(latestVersion);
}

export {
    getLatestWhatsNewRelease,
    getWhatsNewRelease,
    normalizeReleaseVersion,
    whatsNewReleases
};
