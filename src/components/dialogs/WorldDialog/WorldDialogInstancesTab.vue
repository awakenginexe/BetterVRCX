<template>
    <div>
        <div class="flex flex-wrap items-center justify-between gap-3 mb-2">
            <InstanceActivity :active="worldDialog.visible && worldDialog.activeTab === 'Instances'" />
            <label class="flex items-center gap-2 text-sm">
                <Checkbox v-model="hideClosed" @update:model-value="saveClosedFilter" />
                {{ t('instance_improvements.hide_closed') }}
            </label>
        </div>
        <div class="flex items-center text-sm">
            <User />
            {{ t('dialog.world.instances.public_count', { count: worldDialog.ref.publicOccupants }) }}
            <User style="margin-left: 8px" />
            {{
                t('dialog.world.instances.private_count', {
                    count: worldDialog.ref.privateOccupants
                })
            }}
            <Check style="margin-left: 8px" />
            {{
                t('dialog.world.instances.capacity_count', {
                    count: worldDialog.ref.recommendedCapacity,
                    max: worldDialog.ref.capacity
                })
            }}
        </div>
        <div v-for="room in visibleRooms" :key="room.id">
            <template v-if="isAgeGatedInstancesVisible || !(room.ageGate || room.location?.includes('~ageGate'))">
                <div class="bv-instance-card" style="margin: 6px 0">
                    <div class="flex flex-wrap gap-2 whitespace-nowrap overflow-hidden text-ellipsis">
                        <LocationWorld
                            class="text-sm"
                            :locationobject="room.$location"
                            :currentuserid="currentUser.id"
                            :worlddialogshortname="worldDialog.$location.shortName" />
                        <InstanceActionBar
                            class="text-sm"
                            :location="room.$location.tag"
                            :launch-location="room.tag"
                            :instance-location="room.tag"
                            :shortname="room.$location.shortName"
                            :currentlocation="lastLocation.location"
                            :instance="room.ref"
                            :friendcount="room.friendCount"
                            :refresh-tooltip="t('dialog.world.instances.refresh_instance_info')"
                            :show-history="!!instanceJoinHistory.get(room.$location.tag)"
                            :history-tooltip="t('dialog.previous_instances.info')"
                            :on-refresh="() => refreshInstancePlayerCount(room.tag)"
                            :on-history="() => showPreviousInstancesInfoDialog(room.location)" />
                    </div>
                    <div
                        v-if="room.$location.userId || room.users.length"
                        class="flex flex-wrap items-start"
                        style="margin: 8px 0; max-height: unset">
                        <div
                            v-if="room.$location.userId"
                            class="box-border flex items-center p-1.5 text-[13px] cursor-pointer w-[167px] hover:rounded-[25px_5px_5px_25px]"
                            @click="showUserDialog(room.$location.userId)">
                            <template v-if="room.$location.user">
                                <div
                                    class="relative inline-block flex-none size-9 mr-2.5"
                                    :class="userStatusClass(room.$location.user)">
                                    <Avatar class="size-9">
                                        <AvatarImage :src="userImage(room.$location.user, true)" class="object-cover" />
                                        <AvatarFallback>
                                            <User class="size-4 text-muted-foreground" />
                                        </AvatarFallback>
                                    </Avatar>
                                </div>
                                <div class="flex-1 overflow-hidden">
                                    <span
                                        class="block truncate font-medium leading-[18px]"
                                        :style="{ color: room.$location.user.$userColour }"
                                        v-text="room.$location.user.displayName || room.$location.userId" />
                                    <span class="block truncate text-xs">
                                        {{ t('dialog.world.instances.instance_creator') }}
                                    </span>
                                </div>
                            </template>
                            <span v-else v-text="room.$location.userId" />
                        </div>
                        <div
                            v-for="user in room.users"
                            :key="user.id"
                            class="box-border flex items-center p-1.5 text-[13px] cursor-pointer w-[167px] hover:rounded-[25px_5px_5px_25px]"
                            @click="showUserDialog(user.id)">
                            <div class="relative inline-block flex-none size-9 mr-2.5" :class="userStatusClass(user)">
                                <Avatar class="size-9">
                                    <AvatarImage :src="userImage(user, true)" class="object-cover" />
                                    <AvatarFallback>
                                        <User class="size-4 text-muted-foreground" />
                                    </AvatarFallback>
                                </Avatar>
                            </div>
                            <div class="flex-1 overflow-hidden">
                                <span
                                    class="block truncate font-medium leading-[18px]"
                                    :style="{ color: user.$userColour }"
                                    v-text="user.displayName || user.id" />
                                <span v-if="user.location === 'traveling'" class="block truncate text-xs">
                                    <Spinner class="inline-block mr-1" />
                                    <Timer :epoch="user.$travelingToTime" />
                                </span>
                                <span v-else class="block truncate text-xs">
                                    <Timer :epoch="user.$location_at" />
                                </span>
                            </div>
                        </div>
                    </div>
                    <LastKnownPresenceGroup
                        v-if="lastKnownHints(room).length"
                        :observations="lastKnownHints(room)"
                        :historical-only="false"
                        :show-world="false" />
                </div>
            </template>
        </div>
        <LastKnownPresenceGroup
            v-for="group in historicalGroups"
            :key="group.locationTag"
            :show-launch="true"
            :observations="group.observations" />
    </div>
</template>

<script setup>
    import { Check, User } from 'lucide-vue-next';
    import { Avatar, AvatarFallback, AvatarImage } from '@/components/ui/avatar';
    import { Spinner } from '@/components/ui/spinner';
    import { storeToRefs } from 'pinia';
    import { useI18n } from 'vue-i18n';
    import { computed, ref } from 'vue';
    import { Checkbox } from '@/components/ui/checkbox';
    import InstanceActivity from '../InstanceActivity.vue';
    import { isClosedInstance } from '../../../shared/utils/instanceImprovements';
    import configRepository from '../../../services/config';

    import { refreshInstancePlayerCount } from '../../../coordinators/instanceCoordinator';
    import { useUserDisplay } from '../../../composables/useUserDisplay';
    import {
        useAppearanceSettingsStore,
        useFriendStore,
        useInstanceStore,
        useLocationStore,
        useUserStore,
        useWorldStore
    } from '../../../stores';

    import InstanceActionBar from '../../InstanceActionBar.vue';
    import { showUserDialog } from '../../../coordinators/userCoordinator';
    import { useLastKnownPresenceStore } from '../../../addons/lastKnownPresence/store';
    import { getPresenceHints, groupPresenceHints } from '../../../addons/lastKnownPresence/presentation';
    import LastKnownPresenceGroup from '../../../addons/lastKnownPresence/LastKnownPresenceGroup.vue';

    const { t } = useI18n();
    const { userImage, userStatusClass } = useUserDisplay();

    const { isAgeGatedInstancesVisible } = storeToRefs(useAppearanceSettingsStore());

    const userStore = useUserStore();
    const { currentUser } = storeToRefs(userStore);
    const { worldDialog } = storeToRefs(useWorldStore());
    const hideClosed = ref(false);
    let filterChanged = false;
    configRepository
        .getBool('VRCX_hideClosedInstances', false)
        .then((value) => {
            if (!filterChanged) hideClosed.value = value === true;
        })
        .catch(console.error);
    const visibleRooms = computed(() =>
        hideClosed.value ? worldDialog.value.rooms.filter((room) => !isClosedInstance(room)) : worldDialog.value.rooms
    );
    function saveClosedFilter(value) {
        filterChanged = true;
        configRepository.setBool('VRCX_hideClosedInstances', value).catch(console.error);
    }
    const { lastLocation } = storeToRefs(useLocationStore());
    const { showPreviousInstancesInfoDialog } = useInstanceStore();
    const { instanceJoinHistory } = storeToRefs(useInstanceStore());
    const { enabled: lastKnownPresenceEnabled, observations: lastKnownPresenceObservations } =
        storeToRefs(useLastKnownPresenceStore());
    const friendStore = useFriendStore();
    const hints = computed(() =>
        getPresenceHints(
            lastKnownPresenceEnabled.value,
            lastKnownPresenceObservations.value,
            friendStore.friends,
            lastLocation.value.friendList
        ).filter((observation) => observation.worldId === worldDialog.value.id)
    );
    const historicalGroups = computed(() => {
        const liveTags = new Set(worldDialog.value.rooms.map((room) => room.$location.tag));
        return groupPresenceHints(hints.value).filter(
            (group) =>
                !liveTags.has(group.locationTag) &&
                (isAgeGatedInstancesVisible.value || !group.locationTag.includes('~ageGate'))
        );
    });

    function lastKnownHints(room) {
        if (!lastKnownPresenceEnabled.value) return [];
        const presentIds = new Set(room.users.map((user) => user.id));
        if (room.$location.userId) presentIds.add(room.$location.userId);
        return hints.value.filter(
            (observation) => observation.locationTag === room.$location.tag && !presentIds.has(observation.userId)
        );
    }
</script>
