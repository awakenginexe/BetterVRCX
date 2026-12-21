<template>
    <div class="settings-tab-stack flex flex-col gap-5 py-2">
        <SettingsGroup :title="t('view.settings.notifications.notifications.header')">
            <SimpleSwitch
                :label="t('compatibility.bundle_notifications')"
                :value="inventoryBundleNotifications"
                @change="setInventoryBundleNotifications" />
            <SimpleSwitch
                :label="t('compatibility.free_store_notifications')"
                :value="freeStoreItemNotifications"
                @change="setFreeStoreItemNotifications" />
            <SettingsItem :label="t('view.settings.notifications.notifications.layout')">
                <Select :model-value="notificationLayout" @update:modelValue="setNotificationLayout">
                    <SelectTrigger size="sm">
                        <SelectValue />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem value="notification-center">{{
                            t('view.settings.notifications.notifications.layout_notification_center')
                        }}</SelectItem>
                        <SelectItem value="table">{{
                            t('view.settings.notifications.notifications.layout_table')
                        }}</SelectItem>
                    </SelectContent>
                </Select>
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.notification_filter')">
                <Button size="sm" variant="outline" @click="showNotyFeedFiltersDialog">{{
                    t('view.settings.notifications.notifications.notification_filter')
                }}</Button>
            </SettingsItem>

            <SettingsItem
                :label="t('view.settings.notifications.notifications.non_friend_instance_types')"
                :description="t('view.settings.notifications.notifications.non_friend_instance_types_description')">
                <Select
                    :model-value="nonFriendNotificationInstanceTypes"
                    multiple
                    class="w-64"
                    @update:modelValue="setNonFriendNotificationInstanceTypes">
                    <SelectTrigger size="sm">
                        <SelectValue
                            :placeholder="
                                t('view.settings.notifications.notifications.non_friend_instance_types_placeholder')
                            " />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectItem v-for="item in availableInstanceTypes" :key="item.value" :value="item.value">
                            {{ item.label }}
                        </SelectItem>
                    </SelectContent>
                </Select>
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.test_notification')">
                <Button size="sm" variant="outline" @click="testNotification"
                    ><Play />{{ t('view.settings.notifications.notifications.test_notification') }}</Button
                >
            </SettingsItem>
        </SettingsGroup>

        <SettingsGroup :title="t('view.settings.notifications.notifications.desktop_notifications.header')">
            <SettingsItem :label="t('view.settings.notifications.notifications.desktop_notifications.when_to_display')">
                <ToggleGroup
                    type="single"
                    required
                    variant="outline"
                    size="sm"
                    :model-value="desktopToast"
                    @update:model-value="setDesktopToast(String($event))">
                    <ToggleGroupItem value="Never">{{
                        t('view.settings.notifications.notifications.conditions.never')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Desktop Mode">{{
                        t('view.settings.notifications.notifications.conditions.desktop')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Inside VR">{{
                        t('view.settings.notifications.notifications.conditions.inside_vr')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Outside VR">{{
                        t('view.settings.notifications.notifications.conditions.outside_vr')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Game Running">{{
                        t('view.settings.notifications.notifications.conditions.inside_vrchat')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Game Closed">{{
                        t('view.settings.notifications.notifications.conditions.outside_vrchat')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Always">{{
                        t('view.settings.notifications.notifications.conditions.always')
                    }}</ToggleGroupItem>
                </ToggleGroup>
            </SettingsItem>

            <SettingsItem
                :label="
                    t('view.settings.notifications.notifications.desktop_notifications.desktop_notification_while_afk')
                ">
                <Switch
                    :model-value="afkDesktopToast"
                    :ariaLabel="
                        t(
                            'view.settings.notifications.notifications.desktop_notifications.desktop_notification_while_afk'
                        )
                    "
                    @update:modelValue="setAfkDesktopToast" />
            </SettingsItem>

            <SettingsItem
                :label="t('view.settings.notifications.notifications.desktop_notifications.queue_ready_alarm')"
                :description="
                    t('view.settings.notifications.notifications.desktop_notifications.queue_ready_alarm_description')
                "
                toggle>
                <Switch
                    :model-value="queueReadyAlarm"
                    :ariaLabel="t('view.settings.notifications.notifications.desktop_notifications.queue_ready_alarm')"
                    @update:modelValue="setQueueReadyAlarm" />
            </SettingsItem>
        </SettingsGroup>

        <SettingsGroup :title="t('view.settings.notifications.notifications.text_to_speech.header')">
            <SettingsItem :label="t('view.settings.notifications.notifications.text_to_speech.when_to_play')">
                <ToggleGroup
                    type="single"
                    required
                    variant="outline"
                    size="sm"
                    :model-value="notificationTTS"
                    @update:model-value="saveNotificationTTS">
                    <ToggleGroupItem value="Never">{{
                        t('view.settings.notifications.notifications.conditions.never')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Inside VR">{{
                        t('view.settings.notifications.notifications.conditions.inside_vr')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Game Running">{{
                        t('view.settings.notifications.notifications.conditions.inside_vrchat')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Game Closed">{{
                        t('view.settings.notifications.notifications.conditions.outside_vrchat')
                    }}</ToggleGroupItem>
                    <ToggleGroupItem value="Always">{{
                        t('view.settings.notifications.notifications.conditions.always')
                    }}</ToggleGroupItem>
                </ToggleGroup>
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.text_to_speech.tts_voice')">
                <Select
                    :model-value="ttsVoiceIndex"
                    :disabled="notificationTTS === 'Never'"
                    @update:modelValue="(v) => (ttsVoiceIndex = v)">
                    <SelectTrigger size="sm">
                        <SelectValue :placeholder="getTTSVoiceName()" />
                    </SelectTrigger>
                    <SelectContent>
                        <SelectGroup>
                            <SelectItem v-for="(voice, index) in TTSvoices" :key="index" :value="index">
                                {{ voice.name }}
                            </SelectItem>
                        </SelectGroup>
                    </SelectContent>
                </Select>
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.text_to_speech.use_memo_nicknames')">
                <Switch
                    :model-value="notificationTTSNickName"
                    :disabled="notificationTTS === 'Never'"
                    :ariaLabel="t('view.settings.notifications.notifications.text_to_speech.use_memo_nicknames')"
                    @update:modelValue="setNotificationTTSNickName" />
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.text_to_speech.tts_test_placeholder')">
                <Switch
                    :model-value="isTestTTSVisible"
                    :ariaLabel="t('view.settings.notifications.notifications.text_to_speech.tts_test_placeholder')"
                    @update:modelValue="isTestTTSVisible = !isTestTTSVisible" />
            </SettingsItem>

            <div v-if="isTestTTSVisible" class="flex items-center gap-2 mt-1">
                <InputGroupTextareaField
                    v-model="notificationTTSTest"
                    :placeholder="t('view.settings.notifications.notifications.text_to_speech.tts_test_placeholder')"
                    :rows="1"
                    class="w-44"
                    input-class="resize-none min-h-0" />
                <Button size="sm" variant="outline" @click="testNotificationTTS">{{
                    t('view.settings.notifications.notifications.text_to_speech.play')
                }}</Button>
            </div>
        </SettingsGroup>

        <SettingsGroup :title="t('view.settings.notifications.notifications.notification_alarm')">
            <SettingsItem
                :label="t('view.settings.notifications.notifications.notification_alarm')"
                :description="t('view.settings.notifications.notifications.notification_alarm_description')">
                <Button size="sm" variant="outline" @click="showAlarmFeedFiltersDialog">{{
                    t('view.settings.notifications.notifications.notification_alarm')
                }}</Button>
            </SettingsItem>

            <SettingsItem
                :label="t('view.settings.notifications.notifications.notification_alarm_sound')"
                :description="
                    notificationAlarmSound.split(/[\\/]/).pop() ||
                    t('view.settings.notifications.notifications.notification_alarm_sound_default')
                ">
                <Button size="sm" variant="outline" @click="browseNotificationAlarmSound">{{
                    t('view.settings.notifications.notifications.notification_alarm_sound_browse')
                }}</Button>
                <Button
                    v-if="notificationAlarmSound"
                    size="sm"
                    variant="outline"
                    @click="clearNotificationAlarmSound"
                    >{{ t('view.settings.notifications.notifications.notification_alarm_sound_reset') }}</Button
                >
                <Button v-if="isNotificationAlarmPlaying" size="sm" variant="outline" @click="stopNotificationAlarm"
                    ><Square />{{
                        t('view.settings.notifications.notifications.notification_alarm_sound_stop')
                    }}</Button
                >
                <Button v-else size="sm" variant="outline" @click="playNotificationAlarm()"
                    ><Play />{{
                        t('view.settings.notifications.notifications.notification_alarm_sound_preview')
                    }}</Button
                >
            </SettingsItem>

            <SettingsItem :label="t('view.settings.notifications.notifications.notification_alarm_volume')">
                <div class="w-75 max-w-full pt-1">
                    <Slider v-model="notificationAlarmVolumeValue" :min="0" :max="100" />
                </div>
            </SettingsItem>

            <SettingsItem
                :label="t('view.settings.notifications.notifications.notification_alarm_repeat')"
                :description="t('view.settings.notifications.notifications.notification_alarm_repeat_description')"
                toggle>
                <Switch
                    :model-value="notificationAlarmRepeat"
                    :ariaLabel="t('view.settings.notifications.notifications.notification_alarm_repeat')"
                    @update:modelValue="setNotificationAlarmRepeat" />
            </SettingsItem>
        </SettingsGroup>
        <FeedFiltersDialog v-model:feedFiltersDialogMode="feedFiltersDialogMode" />
    </div>
</template>

<script setup>
    import { Select, SelectContent, SelectGroup, SelectItem, SelectTrigger, SelectValue } from '@/components/ui/select';
    import { ToggleGroup, ToggleGroupItem } from '@/components/ui/toggle-group';
    import { Switch } from '@/components/ui/switch';
    import { computed, ref } from 'vue';
    import { Button } from '@/components/ui/button';
    import { InputGroupTextareaField } from '@/components/ui/input-group';
    import { Slider } from '@/components/ui/slider';
    import { Play, Square } from 'lucide-vue-next';
    import { storeToRefs } from 'pinia';
    import { useI18n } from 'vue-i18n';

    import { useNotificationStore, useNotificationsSettingsStore } from '@/stores';

    import FeedFiltersDialog from '../../dialogs/FeedFiltersDialog.vue';
    import SettingsGroup from '../SettingsGroup.vue';
    import SettingsItem from '../SettingsItem.vue';
    import SimpleSwitch from '../SimpleSwitch.vue';

    const { t } = useI18n();

    const notificationsSettingsStore = useNotificationsSettingsStore();

    const {
        desktopToast,
        afkDesktopToast,
        notificationAlarmSound,
        notificationAlarmVolume,
        notificationAlarmRepeat,
        isNotificationAlarmPlaying,
        queueReadyAlarm,
        notificationTTS,
        notificationTTSNickName,
        isTestTTSVisible,
        notificationTTSTest,
        TTSvoices,
        notificationLayout,
        inventoryBundleNotifications,
        freeStoreItemNotifications,
        nonFriendNotificationInstanceTypes
    } = storeToRefs(notificationsSettingsStore);

    const {
        setDesktopToast,
        setAfkDesktopToast,
        browseNotificationAlarmSound,
        clearNotificationAlarmSound,
        playNotificationAlarm,
        stopNotificationAlarm,
        setNotificationAlarmVolume,
        setNotificationAlarmRepeat,
        setQueueReadyAlarm,
        setNotificationTTSNickName,
        setNonFriendNotificationInstanceTypes,
        getTTSVoiceName,
        changeTTSVoice,
        saveNotificationTTS,
        testNotificationTTS,
        setNotificationLayout,
        setInventoryBundleNotifications,
        setFreeStoreItemNotifications
    } = notificationsSettingsStore;

    const availableInstanceTypes = computed(() => [
        { value: 'friends', label: t('dialog.new_instance.access_type_friend') },
        { value: 'friends+', label: t('dialog.new_instance.access_type_friend_plus') },
        { value: 'invite', label: t('dialog.new_instance.access_type_invite') },
        { value: 'invite+', label: t('dialog.new_instance.access_type_invite_plus') },
        { value: 'group', label: t('dialog.new_instance.access_type_group') },
        { value: 'group+', label: `${t('dialog.new_instance.access_type_group')}+` },
        {
            value: 'groupPublic',
            label: `${t('dialog.new_instance.access_type_group')} (${t('dialog.new_instance.group_access_type_public')})`
        },
        { value: 'public', label: t('dialog.new_instance.access_type_public') }
    ]);

    const { testNotification } = useNotificationStore();

    function showAlarmFeedFiltersDialog() {
        feedFiltersDialogMode.value = 'alarm';
    }
    const notificationAlarmVolumeValue = computed({
        get: () => [notificationAlarmVolume.value],
        set: ([volume]) => {
            if (Number.isFinite(volume)) setNotificationAlarmVolume(volume);
        }
    });
    const feedFiltersDialogMode = ref('');

    const ttsVoiceIndex = computed({
        get: () => {
            const currentName = getTTSVoiceName();
            const idx = TTSvoices.value.findIndex((v) => v?.name === currentName);
            return idx >= 0 ? idx : null;
        },
        set: (value) => {
            if (typeof value === 'number') {
                changeTTSVoice(value);
            }
        }
    });

    /**
     *
     */
    function showNotyFeedFiltersDialog() {
        feedFiltersDialogMode.value = 'noty';
    }
</script>
