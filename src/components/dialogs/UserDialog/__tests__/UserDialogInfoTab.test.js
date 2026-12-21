import { beforeEach, describe, expect, test, vi } from 'vitest';
import { createTestingPinia } from '@pinia/testing';
import { flushPromises, shallowMount } from '@vue/test-utils';
import { nextTick } from 'vue';
import { useLastKnownPresenceStore } from '../../../../addons/lastKnownPresence/store';
import { useFriendStore } from '../../../../stores/friend';

vi.mock('vue-i18n', () => ({
    useI18n: () => {
        const { ref } = require('vue');
        return {
            t: (key, params) =>
                params ? `${key}:${JSON.stringify(params)}` : key,
            locale: ref('en')
        };
    },
    createI18n: () => ({
        global: { t: (key) => key },
        install: vi.fn()
    })
}));

vi.mock('../../../../plugins/router', () => {
    const { ref } = require('vue');
    return {
        router: {
            beforeEach: vi.fn(),
            push: vi.fn(),
            replace: vi.fn(),
            currentRoute: ref({ path: '/', name: '', meta: {} }),
            isReady: vi.fn().mockResolvedValue(true)
        },
        initRouter: vi.fn()
    };
});

vi.mock('vue-router', async (importOriginal) => {
    const actual = await importOriginal();
    const { ref } = require('vue');
    return {
        ...actual,
        useRouter: vi.fn(() => ({
            push: vi.fn(),
            replace: vi.fn(),
            currentRoute: ref({ path: '/', name: '', meta: {} })
        }))
    };
});

vi.mock('../../../../plugins/interopApi', () => ({ initInteropApi: vi.fn() }));
vi.mock('../../../../services/database', () => ({
    database: new Proxy(
        {},
        {
            get: (_target, prop) => {
                if (prop === '__esModule') return false;
                return vi.fn().mockResolvedValue(null);
            }
        }
    )
}));

vi.mock('../../../../services/config', () => ({
    default: {
        init: vi.fn(),
        getString: vi.fn().mockImplementation((_k, d) => d ?? '{}'),
        setString: vi.fn(),
        getBool: vi.fn().mockImplementation(async (_k, d) => d ?? false),
        setBool: vi.fn(),
        getInt: vi.fn().mockImplementation((_k, d) => d ?? 0),
        setInt: vi.fn(),
        getFloat: vi.fn().mockImplementation((_k, d) => d ?? 0),
        setFloat: vi.fn(),
        getObject: vi.fn().mockReturnValue(null),
        setObject: vi.fn(),
        getArray: vi.fn().mockReturnValue([]),
        setArray: vi.fn(),
        remove: vi.fn()
    }
}));

vi.mock('../../../../services/jsonStorage', () => ({ default: vi.fn() }));
vi.mock('../../../../services/watchState', () => ({
    watchState: { isLoggedIn: false }
}));
vi.mock('../../../../services/request', () => ({
    request: vi.fn().mockResolvedValue({ json: {} }),
    processBulk: vi.fn(),
    buildRequestInit: vi.fn(),
    parseResponse: vi.fn(),
    shouldIgnoreError: vi.fn(),
    $throw: vi.fn(),
    failedGetRequests: new Map()
}));

import UserDialogInfoTab from '../UserDialogInfoTab.vue';
import { miscRequest } from '../../../../api';
import {
    useAdvancedSettingsStore,
    useAppearanceSettingsStore,
    useLocationStore,
    useModalStore,
    useUserStore
} from '../../../../stores';

/**
 *
 * @param overrides
 */
function mountComponent(overrides = {}) {
    const pinia = createTestingPinia({
        stubActions: (_action, store) => store.$id !== 'LastKnownPresence'
    });

    const appearanceSettingsStore = useAppearanceSettingsStore(pinia);
    appearanceSettingsStore.$patch({
        hideUserNotes: false,
        hideUserMemos: false
    });

    const advancedSettingsStore = useAdvancedSettingsStore(pinia);
    advancedSettingsStore.$patch({
        bioLanguage: 'en',
        translationApi: '',
        translationApiType: 'google'
    });
    const advancedSettings = advancedSettingsStore;
    advancedSettings.translateText = vi.fn().mockResolvedValue('');

    const userStore = useUserStore(pinia);
    userStore.$patch({
        userDialog: {
            id: 'usr_target',
            publicProfileRef: {
                bio: '',
                bioLinks: []
            },
            friend: {
                state: 'online',
                ref: {
                    location: 'wrld_test:123'
                }
            },
            ref: {
                id: 'usr_target',
                location: 'wrld_test:123',
                travelingToLocation: '',
                profilePicOverride: '',
                currentAvatarImageUrl: '',
                currentAvatarTags: [],
                bio: '',
                bioLinks: [],
                state: 'online',
                $online_for: 1000,
                last_login: '2025-01-01T00:00:00.000Z',
                last_activity: '2025-01-01T00:00:00.000Z',
                date_joined: '2020-01-01',
                allowAvatarCopying: true,
                displayName: 'Target'
            },
            $location: {
                tag: 'wrld_test:123',
                shortName: 'Test',
                userId: '',
                user: null
            },
            instance: {
                ref: {},
                friendCount: 0
            },
            users: [
                {
                    id: 'usr_friend_1',
                    displayName: 'Friend A',
                    $userColour: '#ffffff',
                    location: 'traveling',
                    $travelingToTime: Date.now(),
                    $location_at: Date.now()
                }
            ],
            note: '',
            memo: '',
            isRepresentedGroupLoading: false,
            representedGroup: null,
            lastSeen: '2025-01-01T00:00:00.000Z',
            joinCount: 0,
            timeSpent: 0,
            dateFriendedInfo: [],
            unFriended: false,
            dateFriended: '2025-01-01T00:00:00.000Z',
            $homeLocationName: '',
            ...overrides.userDialog
        },
        currentUser: {
            id: 'usr_me',
            allowAvatarCopying: true,
            isBoopingEnabled: true,
            hasSharedConnectionsOptOut: false,
            hasDiscordFriendsOptOut: false,
            homeLocation: '',
            ...overrides.currentUser
        }
    });

    const locationStore = useLocationStore(pinia);
    locationStore.$patch({
        lastLocation: {
            location: 'wrld_test:123'
        }
    });

    const modal = useModalStore(pinia);
    modal.confirm = vi.fn().mockResolvedValue({ ok: false });
    if (overrides.presence) {
        const presence = useLastKnownPresenceStore(pinia);
        presence.setEnabled(true);
        presence.observations.set('usr_target', overrides.presence);
        useFriendStore(pinia).friends.set('usr_target', {
            id: 'usr_target',
            state: 'online',
            ref: { id: 'usr_target', status: 'busy', location: 'private' }
        });
    }

    return shallowMount(UserDialogInfoTab, {
        global: {
            plugins: [pinia],
            stubs: {
                Location: true,
                Timer: true,
                TooltipWrapper: {
                    template:
                        '<div data-testid="tooltip-wrapper"><slot name="content" /><slot /></div>'
                },
                AvatarInfo: true
            }
        }
    });
}

describe('UserDialogInfoTab.vue', () => {
    beforeEach(() => {
        vi.clearAllMocks();
    });

    describe('unit behavior', () => {
        test('onTabActivated fetches VRChat credits only once after first success', async () => {
            const creditsSpy = vi
                .spyOn(miscRequest, 'getVRChatCredits')
                .mockResolvedValue({ json: { balance: 42 } });
            const wrapper = mountComponent();

            wrapper.vm.onTabActivated();
            await flushPromises();
            wrapper.vm.onTabActivated();
            await flushPromises();

            expect(creditsSpy).toHaveBeenCalledTimes(0);
        });
    });

    describe('dom rendering', () => {
        test('shows the latest friended and unfriended dates as separate rows', () => {
            const wrapper = mountComponent({
                userDialog: {
                    dateFriendedInfo: [
                        {
                            type: 'Friend',
                            created_at: '2025-01-01T00:00:00.000Z'
                        },
                        {
                            type: 'Unfriend',
                            created_at: '2025-04-01T00:00:00.000Z'
                        },
                        {
                            type: 'Friend',
                            created_at: '2025-06-01T00:00:00.000Z'
                        },
                        {
                            type: 'Unfriend',
                            created_at: '2025-08-01T00:00:00.000Z'
                        }
                    ],
                    unFriended: true,
                    dateFriended: '2025-08-01T00:00:00.000Z'
                }
            });

            const friended = wrapper.find(
                '[data-testid="friendship-friended"]'
            );
            const unfriended = wrapper.find(
                '[data-testid="friendship-unfriended"]'
            );
            expect(friended.exists()).toBe(true);
            expect(unfriended.exists()).toBe(true);
            expect(friended.text()).not.toContain('—');
            expect(unfriended.text()).not.toContain('—');
        });

        test('shows an unknown friended date when only an unfriend was recorded', () => {
            const wrapper = mountComponent({
                userDialog: {
                    dateFriendedInfo: [
                        {
                            type: 'Unfriend',
                            created_at: '2026-05-22T16:13:47.934Z'
                        }
                    ],
                    unFriended: true,
                    dateFriended: '2026-05-22T16:13:47.934Z'
                }
            });

            expect(
                wrapper.find('[data-testid="friendship-friended"]').text()
            ).toContain('—');
            expect(
                wrapper.find('[data-testid="friendship-unfriended"]').text()
            ).not.toContain('—');
        });

        test('keeps Private and shows Last Seen separately, then removes hints when disabled', async () => {
            const wrapper = mountComponent({
                userDialog: {
                    $location: { tag: 'private', isPrivate: true },
                    users: []
                },
                presence: {
                    userId: 'usr_target',
                    worldId: 'wrld_history',
                    worldName: 'Historical Rooftop',
                    instanceId: '7~friends(usr_owner)',
                    locationTag: 'wrld_history:7~friends(usr_owner)',
                    observedAt: 1000
                }
            });
            expect(wrapper.text()).toContain('location.private');
            expect(wrapper.text()).toContain('last_known_presence.last_seen');
            expect(wrapper.text()).toContain('Historical Rooftop');
            expect(wrapper.find('instance-action-bar-stub').exists()).toBe(
                false
            );
            useLastKnownPresenceStore().enabled = false;
            await nextTick();
            expect(wrapper.text()).toContain('location.private');
            expect(wrapper.text()).not.toContain('Historical Rooftop');
        });

        test('does not show a historical hint alongside directly confirmed local presence', () => {
            const wrapper = mountComponent({
                presence: {
                    userId: 'usr_target',
                    worldId: 'wrld_history',
                    worldName: 'Historical Rooftop',
                    locationTag: 'wrld_history:7',
                    observedAt: 1000
                }
            });
            useLocationStore().lastLocation.friendList.set('usr_target', {
                userId: 'usr_target'
            });
            return nextTick().then(() =>
                expect(wrapper.text()).not.toContain('Historical Rooftop')
            );
        });

        test('renders imported InstanceActionBar and Spinner components when conditions are met', () => {
            const wrapper = mountComponent();

            expect(wrapper.find('instance-action-bar-stub').exists()).toBe(
                true
            );
            expect(wrapper.find('spinner-stub').exists()).toBe(true);
        });

        test('renders bio and bio links from the public profile instead of the remote user response', () => {
            const wrapper = mountComponent({
                userDialog: {
                    ref: {
                        id: 'usr_target',
                        displayName: 'Target',
                        bio: 'stale users bio',
                        bioLinks: ['https://stale.example']
                    },
                    publicProfileRef: {
                        bio: 'fresh profile bio',
                        bioLinks: ['https://fresh.example']
                    }
                }
            });

            expect(wrapper.text()).toContain('fresh profile bio');
            expect(wrapper.text()).not.toContain('stale users bio');
            expect(wrapper.html()).toContain('fresh.example');
            expect(wrapper.html()).not.toContain('stale.example');
        });
    });
});
