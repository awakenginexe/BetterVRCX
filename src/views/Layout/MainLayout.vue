<template>
    <div
        v-if="watchState.isLoggedIn"
        class="bv-main-layout-root flex flex-col flex-1 h-full w-full min-h-0 min-w-0 overflow-hidden">
        <div
            class="bv-main-shell bv-main-shell--photo relative flex flex-col flex-1 h-full w-full min-h-0 min-w-0 overflow-hidden"
            :class="{ 'bv-main-shell--blurred': !isHomeRoute }">
            <!-- The session's photo spans the window behind glass side panels:
                 clear on Home, blurred and darkened on every other page. -->
            <div class="bv-shell-photo" aria-hidden="true">
                <div class="absolute inset-0 bg-cover bg-center" :style="homeBackgroundStyle" />
                <div class="bv-shell-photo-muted" :class="{ 'is-visible': !isHomeRoute }">
                    <div class="absolute inset-0 bg-cover bg-center" :style="homeBackgroundStyle" />
                </div>
                <div class="absolute inset-0" :style="homeOverlayStyle" />
                <div class="absolute inset-0 bg-gradient-to-t from-background/85 via-background/30 via-40% to-transparent" />
            </div>
            <SidebarProvider
                :open="sidebarOpen"
                :width="navWidth"
                :width-icon="68"
                class="bv-left-rail relative flex-1 h-full w-full min-w-0 min-h-0"
                data-shell-region="left-rail"
                @update:open="handleSidebarOpenChange">
                <NavMenu />

                <div
                    v-show="sidebarOpen"
                    class="bv-nav-resize-handle absolute top-0 bottom-0 z-30 w-1 cursor-ew-resize select-none"
                    :style="{ left: 'var(--sidebar-width)' }"
                    aria-label="Resize navigation"
                    @pointerdown.prevent="startNavResize" />

                <SidebarInset class="bv-center-frame flex-1 h-full w-full min-w-0 min-h-0">
                    <ResizablePanelGroup
                        direction="horizontal"
                        :class="[
                            'group/main-layout flex-1 h-full w-full min-w-0',
                            { 'aside-collapsed': isAsideCollapsedStatic }
                        ]"
                        @layout="handleAsideLayout">
                        <template #default>
                            <ResizablePanel
                                id="main-content-panel"
                                :order="1"
                                :size-unit="asideSizeUnit"
                                :min-size="300">
                                <div class="bv-route-content w-full h-full" data-shell-region="content">
                                    <RouterView v-slot="{ Component, route }">
                                        <Transition :name="pageTransitionName" mode="out-in">
                                            <KeepAlive exclude="ChartsInstance, ChartsMutual">
                                                <component :is="Component" :key="route.name || route.path" />
                                            </KeepAlive>
                                        </Transition>
                                    </RouterView>
                                </div>
                            </ResizablePanel>

                            <ResizableHandle
                                with-handle
                                :class="[
                                    isAsideCollapsedStatic ? 'opacity-100' : 'opacity-0',
                                    'z-20 [&>div]:-translate-x-1/2'
                                ]"
                                @dragging="handleAsideDragging"></ResizableHandle>
                            <ResizablePanel
                                id="right-sidebar-panel"
                                ref="asidePanelRef"
                                :default-size="asideDefaultSize"
                                :min-size="asideMinSize"
                                :max-size="asideMaxSize"
                                :collapsed-size="asideCollapsedSize"
                                :size-unit="asideSizeUnit"
                                collapsible
                                :order="2"
                                class="bv-right-rail-panel">
                                <Sidebar :compact="isAsideCollapsedStatic"></Sidebar>
                            </ResizablePanel>
                        </template>
                    </ResizablePanelGroup>
                </SidebarInset>
            </SidebarProvider>
        </div>

        <!-- ## Dialogs ## -->
        <MainDialogContainer></MainDialogContainer>

        <InviteGroupDialog></InviteGroupDialog>
        <GroupEditDialog />
        <GroupEventEditDialog />

        <FullscreenImagePreview></FullscreenImagePreview>

        <LaunchDialog></LaunchDialog>

        <LaunchOptionsDialog></LaunchOptionsDialog>

        <FriendImportDialog></FriendImportDialog>

        <WorldImportDialog></WorldImportDialog>

        <AvatarImportDialog></AvatarImportDialog>

        <ChooseFavoriteGroupDialog></ChooseFavoriteGroupDialog>

        <VRChatConfigDialog></VRChatConfigDialog>

        <PrimaryPasswordDialog></PrimaryPasswordDialog>

        <SendBoopDialog></SendBoopDialog>

        <GlobalToolsDialogs></GlobalToolsDialogs>
        <InventoryBundleDialog />
        <FreeStoreItemDialog />

        <ChangelogDialog></ChangelogDialog>

        <WhatsNewDialog></WhatsNewDialog>

        <SpotlightDialog></SpotlightDialog>
    </div>
</template>

<script setup>
    import { computed, nextTick, onMounted, onUnmounted, ref, watch } from 'vue';
    import { storeToRefs } from 'pinia';

    import { ResizableHandle, ResizablePanel, ResizablePanelGroup } from '../../components/ui/resizable';
    import { SidebarInset, SidebarProvider } from '../../components/ui/sidebar';
    import { useAppearanceSettingsStore } from '../../stores';
    import { useMainLayoutResizable } from '../../composables/useMainLayoutResizable';
    import { watchState } from '../../services/watchState';

    import AvatarImportDialog from '../Favorites/dialogs/AvatarImportDialog.vue';
    import ChangelogDialog from '../Settings/dialogs/ChangelogDialog.vue';
    import ChooseFavoriteGroupDialog from '../../components/dialogs/ChooseFavoriteGroupDialog.vue';
    import FriendImportDialog from '../Favorites/dialogs/FriendImportDialog.vue';
    import FullscreenImagePreview from '../../components/FullscreenImagePreview.vue';
    import GlobalToolsDialogs from '../Tools/components/GlobalToolsDialogs.vue';
    import InventoryBundleDialog from '../../components/dialogs/InventoryBundleDialog.vue';
    import FreeStoreItemDialog from '../../components/dialogs/FreeStoreItemDialog.vue';
    import GroupEditDialog from '../../components/dialogs/GroupDialog/GroupEditDialog.vue';
    import GroupEventEditDialog from '../../components/dialogs/GroupDialog/GroupEventEditDialog.vue';
    import InviteGroupDialog from '../../components/dialogs/InviteGroupDialog.vue';
    import LaunchDialog from '../../components/dialogs/LaunchDialog.vue';
    import LaunchOptionsDialog from '../Settings/dialogs/LaunchOptionsDialog.vue';
    import MainDialogContainer from '../../components/dialogs/MainDialogContainer.vue';
    import NavMenu from '../../components/nav-menu/NavMenu.vue';
    import PrimaryPasswordDialog from '../Settings/dialogs/PrimaryPasswordDialog.vue';
    import SendBoopDialog from '../../components/dialogs/SendBoopDialog.vue';
    import Sidebar from '../Sidebar/Sidebar.vue';
    import VRChatConfigDialog from '../Settings/dialogs/VRChatConfigDialog.vue';
    import WorldImportDialog from '../Favorites/dialogs/WorldImportDialog.vue';
    import SpotlightDialog from '../../components/onboarding/SpotlightDialog.vue';
    import WhatsNewDialog from '../../components/onboarding/WhatsNewDialog.vue';
    import { useRoute, useRouter } from 'vue-router';
    import { DASHBOARD_NAV_KEY_PREFIX } from '../../shared/constants';
    import { navDefinitions } from '../../shared/constants/ui';
    import { NAV_LAYOUT_UPDATED_EVENT } from '../../components/nav-menu/navLayoutEvents';
    import { NAV_CONFIG_KEY } from '../../components/nav-menu/navConfigUtils';
    import { createBaseDefaultNavLayout } from '../../components/nav-menu/navLayoutDefaults';
    import configRepository from '../../services/config';
    import { useHomeBackground } from '../../addons/homeBackground/homeBackgroundStore';

    const route = useRoute();
    const router = useRouter();

    const isHomeRoute = computed(() => route?.name === 'home');
    const {
        state: homeBackgroundState,
        activePhotoUrl,
        backgroundStyle: homeBackgroundStyle,
        overlayStyle: homeOverlayStyle,
        fetchRandomVRChatPhoto
    } = useHomeBackground();

    const currentNavOrder = ref(['home']);
    const pageTransitionName = ref('bv-page-slide-down');
    let removeRouterHook = null;

    async function updateNavOrder() {
        let layout = [];
        try {
            const rawConfig = await configRepository.getString(NAV_CONFIG_KEY, '');
            if (rawConfig) {
                const parsed = JSON.parse(rawConfig);
                if (Array.isArray(parsed)) {
                    layout = parsed;
                } else if (Array.isArray(parsed?.layout)) {
                    layout = parsed.layout;
                }
            }
        } catch (err) {
            console.error('Failed to parse nav menu config for transitions', err);
        }

        if (!layout || !layout.length) {
            layout = createBaseDefaultNavLayout((key) => key);
        }

        const order = ['home'];
        const defMap = new Map(navDefinitions.map((d) => [d.key, d.routeName || d.key]));

        layout.forEach((entry) => {
            if (entry.type === 'item' && entry.key) {
                const routeName = defMap.get(entry.key) || entry.key;
                order.push(entry.key);
                if (routeName !== entry.key) {
                    order.push(routeName);
                }
            } else if (entry.type === 'folder' && Array.isArray(entry.items)) {
                entry.items.forEach((key) => {
                    const routeName = defMap.get(key) || key;
                    order.push(key);
                    if (routeName !== key) {
                        order.push(routeName);
                    }
                });
            }
        });

        currentNavOrder.value = order;
    }

    function getRouteNavIndex(targetRoute) {
        if (!targetRoute) return 0;
        if (
            targetRoute.name === 'home' ||
            targetRoute.path === '/' ||
            targetRoute.path === '/home' ||
            targetRoute.path === ''
        ) {
            return 0;
        }
        if (targetRoute.name === 'dashboard' && targetRoute.params?.id) {
            const dashKey = `${DASHBOARD_NAV_KEY_PREFIX}${targetRoute.params.id}`;
            const idx = currentNavOrder.value.indexOf(dashKey);
            if (idx !== -1) return idx;
        }

        const candidateKeys = [
            targetRoute.name,
            targetRoute.meta?.navKey,
            ...(Array.isArray(targetRoute.meta?.navKeys) ? targetRoute.meta.navKeys : [])
        ].filter(Boolean);

        for (const key of candidateKeys) {
            const idx = currentNavOrder.value.indexOf(key);
            if (idx !== -1) return idx;
        }

        return 999;
    }

    const appearanceSettingsStore = useAppearanceSettingsStore();
    const { navWidth, rightSidebarWidth, isNavCollapsed, isRightSidebarCollapsed } =
        storeToRefs(appearanceSettingsStore);

    const sidebarOpen = computed(() => !isNavCollapsed.value);

    const handleSidebarOpenChange = (open) => {
        appearanceSettingsStore.setNavCollapsed(!open);
    };

    let cleanupNavResize = null;
    const startNavResize = (event) => {
        event.preventDefault();
        const startX = event.clientX;
        const startWidth = navWidth.value;

        const onPointerMove = (moveEvent) => {
            const deltaX = moveEvent.clientX - startX;
            appearanceSettingsStore.setNavWidth(startWidth + deltaX);
        };

        const onPointerUp = () => {
            document.removeEventListener('pointermove', onPointerMove);
            document.removeEventListener('pointerup', onPointerUp);
            document.removeEventListener('pointercancel', onPointerUp);
            cleanupNavResize = null;
        };

        document.addEventListener('pointermove', onPointerMove);
        document.addEventListener('pointerup', onPointerUp);
        document.addEventListener('pointercancel', onPointerUp);
        cleanupNavResize = onPointerUp;
    };

    const {
        asideDefaultSize,
        asideCollapsedSize,
        asideSizeUnit,
        asideMinSize,
        asideMaxSize,
        handleLayout,
        persistLatestLayout,
        isAsideCollapsedStatic,
        isSideBarTabShow
    } = useMainLayoutResizable();

    const asidePanelRef = ref(null);
    const isAsideDragging = ref(false);
    let resizeObserver = null;
    let isRestoringAsideWidth = false;

    const restoreAsideWidth = (targetWidth = rightSidebarWidth.value) => {
        if (
            isRestoringAsideWidth ||
            isAsideDragging.value ||
            isRightSidebarCollapsed.value ||
            !isSideBarTabShow.value ||
            typeof targetWidth !== 'number' ||
            targetWidth <= 0
        ) {
            return;
        }

        const panelElement = asidePanelRef.value?.$el;
        const groupElement = panelElement?.parentElement;
        const groupWidth = groupElement?.getBoundingClientRect?.().width;

        if (typeof groupWidth !== 'number' || groupWidth <= targetWidth || groupWidth < 100) {
            return;
        }

        isRestoringAsideWidth = true;
        try {
            asidePanelRef.value?.resize(targetWidth);
        } finally {
            isRestoringAsideWidth = false;
        }
    };

    const handleAsideDragging = (isDragging) => {
        isAsideDragging.value = isDragging;
        if (!isDragging) {
            persistLatestLayout();
        }
    };

    const handleAsideLayout = (sizes) => {
        handleLayout(sizes);
    };

    watch(
        asidePanelRef,
        (panel) => {
            if (resizeObserver) {
                resizeObserver.disconnect();
                resizeObserver = null;
            }
            const groupEl = panel?.$el?.parentElement;
            if (groupEl && typeof ResizeObserver === 'function') {
                resizeObserver = new ResizeObserver(() => {
                    restoreAsideWidth();
                });
                resizeObserver.observe(groupEl);
            }
        },
        { immediate: true }
    );

    watch(rightSidebarWidth, (width) => {
        restoreAsideWidth(width);
    });

    const handleVisibilityChange = () => {
        if (document.visibilityState === 'visible') {
            restoreAsideWidth();
        }
    };

    onMounted(async () => {
        if (homeBackgroundState.mode === 'vrchat_photos' && !activePhotoUrl.value) {
            fetchRandomVRChatPhoto();
        }
        await updateNavOrder();
        window.addEventListener(NAV_LAYOUT_UPDATED_EVENT, updateNavOrder);
        window.addEventListener('resize', restoreAsideWidth);
        window.addEventListener('focus', restoreAsideWidth);
        document.addEventListener('visibilitychange', handleVisibilityChange);

        removeRouterHook = router.beforeEach((to, from) => {
            const fromIdx = getRouteNavIndex(from);
            const toIdx = getRouteNavIndex(to);
            if (toIdx > fromIdx) {
                // Moving DOWN in sidebar -> New page slides UP into view
                pageTransitionName.value = 'bv-page-slide-down';
            } else if (toIdx < fromIdx) {
                // Moving UP in sidebar -> New page slides DOWN into view
                pageTransitionName.value = 'bv-page-slide-up';
            }
        });
    });

    watch(isSideBarTabShow, async (show) => {
        await nextTick();
        if (show) {
            if (!isRightSidebarCollapsed.value) {
                asidePanelRef.value?.expand();
            } else {
                asidePanelRef.value?.collapse();
            }
        } else {
            asidePanelRef.value?.collapse();
        }
    });

    watch(isRightSidebarCollapsed, async (collapsed) => {
        if (!isSideBarTabShow.value) return;
        await nextTick();
        if (collapsed) {
            asidePanelRef.value?.collapse();
        } else {
            asidePanelRef.value?.expand();
        }
    });

    onUnmounted(() => {
        removeRouterHook?.();
        cleanupNavResize?.();
        if (resizeObserver) {
            resizeObserver.disconnect();
            resizeObserver = null;
        }
        window.removeEventListener(NAV_LAYOUT_UPDATED_EVENT, updateNavOrder);
        window.removeEventListener('resize', restoreAsideWidth);
        window.removeEventListener('focus', restoreAsideWidth);
        document.removeEventListener('visibilitychange', handleVisibilityChange);
    });

    watch(
        () => watchState.isLoggedIn,
        (isLoggedIn) => {
            if (!isLoggedIn) {
                router.replace({ name: 'login' });
            }
        },
        { immediate: true }
    );
</script>

<style scoped>
    .bv-main-shell {
        background: var(--bv-bg-base);
    }

    .bv-nav-resize-handle {
        transition: background-color var(--bv-duration-fast) var(--bv-ease-out);
    }

    .bv-nav-resize-handle:hover,
    .bv-nav-resize-handle:focus-visible {
        background: var(--bv-accent-primary);
    }

    .bv-center-frame {
        background: var(--bv-bg-base);
    }

    /* Static layer painted under everything else in the shell; no animation. */
    .bv-shell-photo {
        position: absolute;
        inset: 0;
        overflow: hidden;
        pointer-events: none;
    }

    /* A pre-blurred copy cross-fades in off Home: only opacity animates, so the blur is painted once. */
    .bv-shell-photo-muted {
        position: absolute;
        inset: 0;
        opacity: 0;
        filter: blur(40px) brightness(0.8) saturate(1.2);
        transition: opacity var(--bv-motion-enter) var(--bv-ease-out);
    }

    .bv-shell-photo-muted.is-visible {
        opacity: 1;
    }

    .bv-main-shell--photo .bv-center-frame {
        background: transparent;
    }

    .bv-route-content {
        display: flex;
        min-width: 0;
        min-height: 0;
        height: 100%;
        padding-inline: var(--bv-space-4);
    }

    .bv-route-content > :deep(*) {
        min-width: 0;
        min-height: 0;
        flex: 1;
    }

    /* The rail itself is a floating card (.bv-right-sidebar); this gap lets it float. */
    .bv-right-rail-panel {
        min-width: 0;
        overflow: hidden;
        padding: 8px 8px 8px 0;
    }

    @media (min-width: 1024px) {
        .bv-route-content {
            padding-inline: var(--bv-space-5);
        }
    }
</style>
