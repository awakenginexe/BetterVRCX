<template>
    <div class="relative bv-entity-card overflow-hidden flex flex-col">
        <ProfileEffect :profile-effect="profileEffectId" class="z-30" />
        <div class="relative w-full aspect-17/6">
            <div
                v-if="
                    userDialog.loading ||
                    profileImageError ||
                    userDialog.ref.bannerType === 'color' ||
                    !userDialog.ref.bannerUrl
                "
                class="absolute inset-0"
                :style="{
                    backgroundColor: userDialog.ref.bannerColor ? `#${userDialog.ref.bannerColor}` : 'hsl(var(--muted))'
                }"></div>
            <img
                v-else
                class="absolute inset-0 block h-full w-full cursor-pointer object-cover"
                :src="userDialog.ref.bannerUrl"
                @click="showFullscreenImageDialog(userDialog.ref.bannerUrl)"
                @error="profileImageError = true"
                loading="lazy" />
            <div class="absolute bottom-0 pt-10 right-2.5 z-10 translate-y-1/2 flex gap-1.5">
                <TooltipWrapper
                    v-if="userDialog.isBlock"
                    :content="t('dialog.user.actions.moderation_block')"
                    side="top">
                    <XCircle class="h-6 w-6 text-red-400" />
                </TooltipWrapper>
                <TooltipWrapper v-if="userDialog.isMute" :content="t('dialog.user.actions.moderation_mute')" side="top">
                    <VolumeX class="h-6 w-6 text-red-400" />
                </TooltipWrapper>
                <TooltipWrapper
                    v-if="userDialog.isMuteChat"
                    :content="t('dialog.user.actions.moderation_disable_chatbox')"
                    side="top">
                    <MessageCircle class="h-6 w-6 text-red-400" />
                </TooltipWrapper>
                <TooltipWrapper
                    v-if="userDialog.isHideAvatar"
                    :content="t('dialog.user.actions.moderation_hide_avatar')"
                    side="top">
                    <User class="h-6 w-6 text-red-400" />
                </TooltipWrapper>
                <TooltipWrapper
                    v-if="userDialog.isInteractOff"
                    :content="t('dialog.user.actions.moderation_disable_avatar_interaction')"
                    side="top">
                    <Hand class="h-6 w-6 text-red-400" />
                </TooltipWrapper>
            </div>
            <div class="absolute bottom-0 left-3 z-30 translate-y-1/2 bv-entity-hero-avatar-frame size-24">
                <div
                    class="bv-entity-hero-avatar bv-avatar-halo relative size-full overflow-hidden rounded-full"
                    :data-status="userDialog.ref.status">
                    <Skeleton
                        v-if="userDialog.loading && !userDialog.ref.displayName"
                        class="w-full! h-full! rounded-none" />
                    <Image
                        v-else-if="userIconError || !userImage(userDialog.publicProfileRef, true, '256')"
                        class="w-full! h-full! object-cover text-muted-foreground bg-accent" />
                    <img
                        v-else
                        class="w-full h-full object-cover cursor-pointer transition-transform duration-300 hover:scale-105"
                        :src="userImage(userDialog.publicProfileRef, true, '256')"
                        @click.stop="
                            showFullscreenImageDialog(
                                convertFileUrlToImageUrl(userDialog.publicProfileRef?.iconUrl, 2048)
                            )
                        "
                        @error="userIconError = true"
                        loading="lazy" />
                </div>
                <IconFrame :icon-frame="profileIconFrameId" />
            </div>
        </div>

        <div class="relative isolate z-10 flex flex-col gap-2 px-3 pb-3 pt-15">
            <template v-if="userDialog.loading && !userDialog.ref.displayName">
                <div class="flex items-start justify-between gap-1.5">
                    <div class="flex-1 min-w-0 space-y-1.5 py-0.5">
                        <Skeleton class="h-5 w-36 rounded-md" />
                        <Skeleton class="h-3.5 w-48 rounded-md" />
                    </div>
                </div>
                <div class="flex flex-wrap gap-1 text-[11px] pt-1">
                    <Skeleton class="h-5 w-20 rounded-md" />
                    <Skeleton class="h-5 w-16 rounded-md" />
                    <Skeleton class="h-5 w-14 rounded-md" />
                </div>
            </template>
            <template v-else>
                <div class="flex items-start gap-1.5">
                    <div class="flex-1 min-w-0">
                        <div class="flex flex-wrap items-center gap-x-1 leading-snug">
                            <template v-if="userDialog.previousDisplayNames.length > 0">
                                <TooltipWrapper side="bottom">
                                    <template #content>
                                        <span>{{ t('dialog.user.previous_display_names') }}</span>
                                        <div
                                            v-for="data in userDialog.previousDisplayNames"
                                            :key="data.displayName"
                                            placement="top">
                                            <span>{{ data.displayName }}</span>
                                            <span v-if="data.updated_at">
                                                &horbar; {{ formatDateFilter(data.updated_at, 'long') }}</span
                                            >
                                        </div>
                                    </template>
                                    <ChevronDown class="inline-block" />
                                </TooltipWrapper>
                            </template>
                            <span
                                class="font-bold cursor-pointer wrap-anywhere"
                                v-text="userDialog.ref.displayName || userDialog.id"
                                :title="userDialog.ref.displayName || userDialog.id"
                                @click="copyUserDisplayName(userDialog.ref.displayName)"></span>
                            <VrcPlusBadge v-if="isVrcPlusUser" size="md" class="ml-1" />
                            <TooltipWrapper
                                v-if="userDialog.publicProfileRef?.isEconomyCreator"
                                side="top"
                                :content="t('dialog.user.info.economy_creator')">
                                <BadgeCheck class="h-3.5 w-3.5 text-[#3b82f6]" />
                            </TooltipWrapper>

                            <TooltipWrapper
                                v-if="userDialog.ref.pronouns"
                                side="top"
                                :content="t('dialog.user.pronouns')">
                                <span class="x-grey font-mono text-xs" v-text="userDialog.ref.pronouns"></span>
                            </TooltipWrapper>
                        </div>
                        <template v-if="userDialog.ref.id === currentUser.id">
                            <span
                                class="x-grey font-mono text-xs cursor-pointer"
                                v-text="currentUser.username"
                                @click="copyToClipboard(currentUser.username)"></span>
                        </template>
                        <div
                            v-if="userDialog.ref.status || userDialog.ref.statusDescription"
                            class="mt-1 flex items-center gap-1.5 text-xs text-muted-foreground"
                            :class="{ 'cursor-pointer hover:text-foreground': userDialog.ref.id === currentUser.id }"
                            @click="userDialog.ref.id === currentUser.id ? showEditProfileDialog() : undefined">
                            <TooltipWrapper v-if="userDialog.ref.status" side="top">
                                <template #content>
                                    <span>{{ getUserStateText(userDialog.ref) }}</span>
                                </template>
                                <i class="x-user-status mt-0.5 flex-none" :class="userStatusClass(userDialog.ref)"></i>
                            </TooltipWrapper>
                            <div class="min-w-0">
                                <span v-if="!userDialog.ref.statusDescription" class="block wrap-anywhere">{{
                                    getUserStateText(userDialog.ref)
                                }}</span>
                                <span v-if="userDialog.ref.statusDescription" class="block wrap-anywhere">{{
                                    userDialog.ref.statusDescription
                                }}</span>
                            </div>
                        </div>
                    </div>
                    <UserActionDropdown class="flex-none mt-0.5" :user-dialog-command="userDialogCommand" />
                </div>

                <div class="flex flex-wrap gap-1 text-[11px]" v-if="!userDialog.loading">
                    <TooltipWrapper side="top" :content="t('dialog.user.tags.trust_level')">
                        <Badge
                            variant="outline"
                            class="name h-5 px-1.5 text-[11px] leading-none"
                            :class="userDialog.ref.$trustClass">
                            <Shield class="h-2.5 w-2.5" /> {{ userDialog.ref.$trustLevel }}
                        </Badge>
                    </TooltipWrapper>

                    <TooltipWrapper
                        v-if="userDialog.id === currentUser.id && currentUser.accountStanding"
                        side="top"
                        :content="t('profile_improvements.account_standing')">
                        <Badge
                            data-account-standing
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none capitalize"
                            :class="
                                currentUser.accountStanding === 'good'
                                    ? 'text-green-500 border-green-500!'
                                    : 'text-amber-500 border-amber-500!'
                            ">
                            <ShieldCheck v-if="currentUser.accountStanding === 'good'" class="h-2.5 w-2.5" />
                            <ShieldAlert v-else class="h-2.5 w-2.5" />
                            {{ currentUser.accountStanding }}
                        </Badge>
                    </TooltipWrapper>

                    <TooltipWrapper
                        v-if="userDialog.ref.ageVerified && userDialog.ref.ageVerificationStatus"
                        side="top"
                        :content="t('dialog.user.tags.age_verified')">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none text-[#3b82f6] border-[#3b82f6]!">
                            <template v-if="userDialog.ref.ageVerificationStatus === '18+'">
                                <IdCard class="h-2.5 w-2.5" /> 18+
                            </template>
                            <template v-else>
                                <IdCard class="h-2.5 w-2.5" />
                            </template>
                        </Badge>
                    </TooltipWrapper>

                    <TooltipWrapper
                        v-if="userDialog.isFriend && userDialog.friend"
                        side="top"
                        :content="t('dialog.user.tags.friend_number')">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none text-amber-400 border-amber-400!">
                            <UserPlus class="h-2.5 w-2.5" />
                            {{ userDialog.ref.$friendNumber ? userDialog.ref.$friendNumber : '' }}
                        </Badge>
                    </TooltipWrapper>
                    <TooltipWrapper
                        v-if="userDialog.mutualFriendCount"
                        side="top"
                        :content="t('dialog.user.tags.mutual_friends')">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none border-zinc-500/50! dark:border-zinc-400!">
                            <Users class="h-2.5 w-2.5" />
                            {{ userDialog.mutualFriendCount }}
                        </Badge>
                    </TooltipWrapper>
                    <TooltipWrapper
                        v-if="userDialog.mutualGroupCount"
                        side="top"
                        :content="t('dialog.user.tags.mutual_groups')">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none border-zinc-500/50! dark:border-zinc-400!">
                            <Network class="h-2.5 w-2.5" />
                            {{ userDialog.mutualGroupCount }}
                        </Badge>
                    </TooltipWrapper>
                    <TooltipWrapper
                        v-if="userDialog.ref.discordId"
                        side="top"
                        :content="t('dialog.user.tags.open_in_discord')">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] leading-none text-[#7289da] border-[#7289da]! cursor-pointer"
                            @click="openDiscordProfile(userDialog.ref.discordId)">
                            <i
                                class="ri-discord-line inline-flex mt-0.5 h-2.5 w-2.5 items-center justify-center text-[10px] leading-none before:block before:leading-none"></i>
                            {{ t('dialog.user.tags.discord') }}
                        </Badge>
                    </TooltipWrapper>
                    <Badge
                        v-if="userDialog.ref.$isTroll"
                        variant="outline"
                        class="x-tag-troll h-5 px-1.5 text-[11px] leading-none">
                        {{ t('view.settings.appearance.user_colors.trust_levels.nuisance') }}
                    </Badge>
                    <Badge
                        v-if="userDialog.ref.$isProbableTroll"
                        variant="outline"
                        class="x-tag-troll h-5 px-1.5 text-[11px] leading-none">
                        {{ t('view.favorite.avatars.almost_nuisance') }}
                    </Badge>
                    <Badge
                        v-if="userDialog.ref.$isModerator"
                        variant="outline"
                        class="x-tag-vip h-5 px-1.5 text-[11px] leading-none">
                        {{ t('dialog.user.tags.vrchat_team') }}
                    </Badge>
                    <TooltipWrapper v-if="userDialog.ref.$platform === 'standalonewindows'" side="top" content="PC">
                        <Badge variant="outline" class="h-5 px-1.5 text-[11px] text-platform-pc border-platform-pc!">
                            <Monitor class="h-3 w-3 text-platform-pc" />
                            PC
                        </Badge>
                    </TooltipWrapper>
                    <TooltipWrapper v-else-if="userDialog.ref.$platform === 'android'" side="top" content="Android">
                        <Badge
                            variant="outline"
                            class="h-5 px-1.5 text-[11px] text-platform-quest border-platform-quest!">
                            <Smartphone class="h-3 w-3 text-platform-quest" />
                            Android
                        </Badge>
                    </TooltipWrapper>
                    <TooltipWrapper v-else-if="userDialog.ref.$platform === 'ios'" side="top" content="iOS">
                        <Badge variant="outline" class="h-5 px-1.5 text-[11px] text-platform-ios border-platform-ios">
                            <Apple class="h-3 w-3 text-platform-ios" />
                            iOS
                        </Badge>
                    </TooltipWrapper>
                    <Badge
                        v-else-if="userDialog.ref.$platform"
                        variant="outline"
                        class="h-5 px-1.5 text-[11px] leading-none text-muted-foreground">
                        {{ userDialog.ref.$platform }}
                    </Badge>
                    <Badge
                        v-if="userDialog.ref.$customTag"
                        variant="outline"
                        class="name h-5 px-1.5 text-[11px] leading-none"
                        :style="{
                            color: userDialog.ref.$customTagColour,
                            'border-color': userDialog.ref.$customTagColour
                        }"
                        >{{ userDialog.ref.$customTag }}</Badge
                    >
                </div>
                <div class="flex flex-wrap gap-1 text-[11px] pt-1" v-else>
                    <Skeleton class="h-5 w-20 rounded-md" />
                    <Skeleton class="h-5 w-16 rounded-md" />
                </div>

                <div v-if="userDialog.ref.$languages && userDialog.ref.$languages.length" class="flex flex-wrap gap-1">
                    <Badge
                        v-for="item in userDialog.ref.$languages"
                        :key="item.key"
                        variant="outline"
                        class="h-5 px-1.5 inline-flex items-center gap-1 text-[11px] leading-none border-muted-foreground/30">
                        <span class="flags inline-block shrink-0 self-center" :class="languageClass(item.key)"></span>
                        <span class="inline-flex items-center leading-none">{{ item.value }} ({{ item.key }})</span>
                    </Badge>
                </div>

                <div
                    v-if="userDialog.publicProfileRef?.badges && userDialog.publicProfileRef.badges.length"
                    class="flex flex-wrap gap-1.5">
                    <TooltipWrapper v-for="badge in userDialog.publicProfileRef.badges" :key="badge.badgeId" side="top">
                        <template #content>
                            <span>{{ badge.badgeName }}</span>
                            <span v-if="badge.hidden">&nbsp;(Hidden)</span>
                        </template>
                        <div style="display: inline-block">
                            <Popover>
                                <PopoverTrigger asChild>
                                    <img
                                        class="cursor-pointer hover:grayscale-0"
                                        :src="badge.badgeImageUrl"
                                        style="
                                            height: 30px;
                                            width: 30px;
                                            border-radius: var(--radius-sm);
                                            object-fit: cover;
                                        "
                                        :class="{ grayscale: badge.hidden }"
                                        loading="lazy" />
                                </PopoverTrigger>
                                <PopoverContent side="right" class="w-75">
                                    <img
                                        :src="badge.badgeImageUrl"
                                        :class="['cursor-pointer', 'max-w-full', 'max-h-full']"
                                        @click="showFullscreenImageDialog(badge.badgeImageUrl)"
                                        loading="lazy" />
                                    <br />
                                    <div style="display: block; width: 275px; word-break: normal">
                                        <span>{{ badge.badgeName }}</span>
                                        <br />
                                        <span class="x-grey text-xs">{{ badge.badgeDescription }}</span>
                                        <br />
                                        <span v-if="badge.assignedAt" class="x-grey font-mono text-xs">
                                            {{ t('dialog.user.badges.assigned') }}:
                                            {{ formatDateFilter(badge.assignedAt, 'long') }}
                                        </span>
                                        <template v-if="userDialog.id === currentUser.id">
                                            <br />
                                            <label class="inline-flex items-center gap-2" style="margin-top: 6px">
                                                <Checkbox
                                                    v-model="badge.hidden"
                                                    @update:modelValue="toggleBadgeVisibility(badge)" />
                                                <span>{{ t('dialog.user.badges.hidden') }}</span>
                                            </label>
                                            <br />
                                            <label class="inline-flex items-center gap-2">
                                                <Checkbox
                                                    v-model="badge.showcased"
                                                    @update:modelValue="toggleBadgeShowcased(badge)" />
                                                <span>{{ t('dialog.user.badges.showcased') }}</span>
                                            </label>
                                        </template>
                                    </div>
                                </PopoverContent>
                            </Popover>
                        </div>
                    </TooltipWrapper>
                </div>

                <div
                    v-if="currentUser.id === userDialog.id"
                    class="border-t border-muted-foreground/20 flex flex-col gap-1.5">
                    <div
                        v-if="currentUser.ageVerified"
                        class="flex justify-between items-center text-xs cursor-pointer hover:text-foreground"
                        @click="toggleAgeVerificationVisibility">
                        <span class="text-muted-foreground">{{ t('dialog.user.info.display_age_verification') }}</span>
                        <span class="text-muted-foreground">{{
                            currentUser.ageVerificationStatus !== 'hidden'
                                ? t('dialog.user.info.avatar_cloning_allow')
                                : t('dialog.user.info.avatar_cloning_deny')
                        }}</span>
                    </div>
                    <div
                        class="flex justify-between items-center text-xs cursor-pointer hover:text-foreground mt-1.5"
                        @click="toggleAvatarCopying">
                        <span class="text-muted-foreground">{{ t('dialog.user.info.avatar_cloning') }}</span>
                        <span class="text-muted-foreground">{{
                            currentUser.allowAvatarCopying
                                ? t('dialog.user.info.avatar_cloning_allow')
                                : t('dialog.user.info.avatar_cloning_deny')
                        }}</span>
                    </div>
                    <div
                        class="flex justify-between items-center text-xs cursor-pointer hover:text-foreground"
                        @click="toggleAllowBooping">
                        <span class="text-muted-foreground">{{ t('dialog.user.info.booping') }}</span>
                        <span class="text-muted-foreground">{{
                            currentUser.isBoopingEnabled
                                ? t('dialog.user.info.avatar_cloning_allow')
                                : t('dialog.user.info.avatar_cloning_deny')
                        }}</span>
                    </div>
                    <div
                        class="flex justify-between items-center text-xs cursor-pointer hover:text-foreground"
                        @click="toggleSharedConnectionsOptOut">
                        <span class="text-muted-foreground">{{ t('dialog.user.info.show_mutual_friends') }}</span>
                        <span class="text-muted-foreground">{{
                            !currentUser.hasSharedConnectionsOptOut
                                ? t('dialog.user.info.avatar_cloning_allow')
                                : t('dialog.user.info.avatar_cloning_deny')
                        }}</span>
                    </div>
                    <div
                        class="flex justify-between items-center text-xs cursor-pointer hover:text-foreground"
                        @click="toggleDiscordFriendsOptOut">
                        <span class="text-muted-foreground">{{ t('dialog.user.info.show_discord_connections') }}</span>
                        <span class="text-muted-foreground">{{
                            !currentUser.hasDiscordFriendsOptOut
                                ? t('dialog.user.info.avatar_cloning_allow')
                                : t('dialog.user.info.avatar_cloning_deny')
                        }}</span>
                    </div>
                </div>
            </template>
        </div>
    </div>

    <div class="bv-entity-card p-3 flex flex-col mt-2">
        <div class="bv-entity-card-header" :style="{ color: userDialog.theme.subtextColor }">
            {{ t('dialog.user.info.avatar_info') }}
            <span class="text-[10px] font-bold uppercase tracking-wide text-muted-foreground">
                <TooltipWrapper
                    v-if="!userDialog.loading && !avatarImageUrl"
                    side="top"
                    :content="t('dialog.user.info.icon_hides_avatar')">
                    <Info class="inline-block h-3 w-3 align-middle" :style="{ color: userDialog.theme.iconColor }" />
                </TooltipWrapper>
            </span>
        </div>
        <template v-if="userDialog.loading && !avatarImageUrl && !avatarThumbnailImageUrl && !verifiedObservedAvatar">
            <div class="flex items-center justify-between gap-2">
                <div class="space-y-1.5 flex-1">
                    <Skeleton class="h-3.5 w-28 rounded-md" />
                    <Skeleton class="h-3 w-20 rounded-md" />
                </div>
                <Skeleton class="h-12 w-16 rounded-lg flex-none" />
            </div>
        </template>
        <div v-else class="text-xs flex justify-between gap-2">
            <AvatarInfo
                :key="userDialog.id"
                :imageurl="avatarImageUrl"
                :userid="userDialog.id"
                :avatartags="avatarTags"
                :observed-avatar="verifiedObservedAvatar"
                style="display: inline-block" />
            <img
                v-if="avatarThumbnailImageUrl"
                class="h-12 w-16 rounded-lg object-cover cursor-pointer flex-none border border-(--bv-border-default)"
                :src="avatarThumbnailImageUrl"
                @click="showFullscreenImageDialog(avatarImageUrl || avatarThumbnailImageUrl)"
                loading="lazy" />
        </div>
    </div>

    <div class="bv-entity-card p-3 flex flex-col mt-2">
        <div class="bv-entity-card-header" :style="{ color: userDialog.theme.subtextColor }">
            {{ t('dialog.user.info.represented_group') }}
        </div>
        <template v-if="userDialog.loading || userDialog.isRepresentedGroupLoading">
            <div class="flex items-center justify-between gap-2">
                <div class="space-y-1.5 flex-1">
                    <Skeleton class="h-3.5 w-32 rounded-md" />
                    <Skeleton class="h-3 w-16 rounded-md" />
                </div>
                <Skeleton class="size-10 rounded-lg flex-none" />
            </div>
        </template>

        <template v-else-if="userDialog.representedGroup && userDialog.representedGroup.isRepresenting">
            <div class="bv-friend-row gap-2.5" @click="showGroupDialog(userDialog.representedGroup.groupId)">
                <div class="flex-1 min-w-0">
                    <div class="text-xs font-medium truncate">
                        <span v-if="userDialog.representedGroup.ownerId === userDialog.id" class="mr-1">👑</span>
                        <span v-text="userDialog.representedGroup.name"></span>
                    </div>
                    <div class="text-xs text-muted-foreground">({{ userDialog.representedGroup.memberCount }})</div>
                </div>
                <div style="display: inline-block; flex: none; margin-right: 0">
                    <Avatar
                        class="cursor-pointer size-10! rounded-lg!"
                        @click.stop="showFullscreenImageDialog(userDialog.representedGroup.iconUrl)">
                        <AvatarImage :src="userDialog.representedGroup.$thumbnailUrl" />
                        <AvatarFallback class="rounded-lg!">
                            <Image class="size-4 text-muted-foreground" />
                        </AvatarFallback>
                    </Avatar>
                </div>
            </div>

            <div class="mt-2" v-if="userDialog.representedGroup.bannerUrl">
                <img
                    class="w-full rounded-lg object-cover cursor-pointer h-[80px] aspect-6/1 border border-(--bv-border-default)"
                    :src="userDialog.representedGroup.bannerUrl"
                    @click="showFullscreenImageDialog(userDialog.representedGroup.bannerUrl)"
                    loading="lazy" />
            </div>
        </template>
        <div v-else class="text-xs text-muted-foreground">—</div>
    </div>
</template>

<script setup>
    import {
        Apple,
        BadgeCheck,
        ChevronDown,
        IdCard,
        Image,
        Info,
        Monitor,
        Network,
        Shield,
        ShieldCheck,
        ShieldAlert,
        Smartphone,
        Hand,
        UserPlus,
        Users,
        XCircle,
        VolumeX,
        MessageCircle,
        User
    } from 'lucide-vue-next';
    import { computed, ref, watch } from 'vue';
    import { storeToRefs } from 'pinia';
    import { useI18n } from 'vue-i18n';
    import { userRequest } from '../../../api';

    import { Avatar, AvatarFallback, AvatarImage } from '@/components/ui/avatar';
    import {
        convertFileUrlToImageUrl,
        copyToClipboard,
        formatDateFilter,
        languageClass,
        openDiscordProfile
    } from '../../../shared/utils';
    import { useUserDisplay } from '../../../composables/useUserDisplay';
    import { Popover, PopoverContent, PopoverTrigger } from '../../ui/popover';
    import {
        useAvatarStore,
        useAvatarProviderStore,
        useGalleryStore,
        useGameLogStore,
        useGameStore,
        useLocationStore,
        usePhotonStore,
        useUserStore
    } from '../../../stores';
    import { observedAvatarRequester } from '../../../services/observedAvatarRequest';
    import { getAvatarName, lookupAvatarsByAuthor } from '../../../coordinators/avatarCoordinator';
    import { Badge } from '../../ui/badge';
    import { Checkbox } from '../../ui/checkbox';
    import { Skeleton } from '@/components/ui/skeleton';
    import VrcPlusBadge from '@/components/common/VrcPlusBadge.vue';
    import IconFrame from '../../IconFrame.vue';
    import ProfileEffect from '../../ProfileEffect.vue';

    import UserActionDropdown from './UserActionDropdown.vue';

    import { showGroupDialog } from '@/coordinators/groupCoordinator';

    const props = defineProps({
        getUserStateText: {
            type: Function,
            required: true
        },
        copyUserDisplayName: {
            type: Function,
            required: true
        },
        toggleBadgeVisibility: {
            type: Function,
            required: true
        },
        toggleBadgeShowcased: {
            type: Function,
            required: true
        },
        userDialogCommand: {
            type: Function,
            required: true
        }
    });

    const { t } = useI18n();

    const { userDialog, currentUser, isLocalUserVrcPlusSupporter } = storeToRefs(useUserStore());
    const { isGameRunning } = storeToRefs(useGameStore());
    const { photonLobbyCurrent, photonLobbyAvatars } = storeToRefs(usePhotonStore());
    const { lastLocation } = storeToRefs(useLocationStore());
    const gameLogStore = useGameLogStore();
    const avatarStore = useAvatarStore();
    const avatarProviderStore = useAvatarProviderStore();
    const verifiedObservedAvatar = ref(null);
    // The API no longer gives other users' currentAvatarImageUrl; their iconUrl is the avatar image when no custom icon is set.
    const hasAvatarSet = ref(false);
    const isSelf = computed(() => userDialog.value.id === currentUser.value.id);
    const iconAvatarUrl = computed(() => (hasAvatarSet.value ? userDialog.value.publicProfileRef?.iconUrl || '' : ''));
    const avatarImageUrl = computed(() => {
        if (verifiedObservedAvatar.value) return verifiedObservedAvatar.value.imageUrl;
        return isSelf.value ? currentUser.value.currentAvatarImageUrl : iconAvatarUrl.value;
    });
    const avatarThumbnailImageUrl = computed(() => {
        if (verifiedObservedAvatar.value) return verifiedObservedAvatar.value.thumbnailImageUrl;
        return isSelf.value ? currentUser.value.currentAvatarThumbnailImageUrl : iconAvatarUrl.value;
    });
    const avatarTags = computed(() =>
        verifiedObservedAvatar.value ? verifiedObservedAvatar.value.tags || [] : userDialog.value.ref.currentAvatarTags
    );
    const observedAvatarId = computed(() => {
        if (!isGameRunning.value || !userDialog.value.id) return '';
        const isPresent = [...photonLobbyCurrent.value.values()].some((user) => user?.id === userDialog.value.id);
        return isPresent ? photonLobbyAvatars.value.get(userDialog.value.id) || '' : '';
    });
    const isPresentInGameLog = computed(
        () => isGameRunning.value && lastLocation.value.playerList.has(userDialog.value.id)
    );
    const loggedAvatarName = computed(
        () => gameLogStore.state.lastLocationAvatarList.get(userDialog.value.ref.displayName) || ''
    );

    watch(
        [() => userDialog.value.id, observedAvatarId],
        async ([userId, avatarId], _previous, onCleanup) => {
            verifiedObservedAvatar.value = null;
            if (!avatarId) return;

            let cancelled = false;
            onCleanup(() => (cancelled = true));
            try {
                const response = await observedAvatarRequester.getAvatar(
                    avatarId,
                    () => cancelled || userDialog.value.id !== userId || observedAvatarId.value !== avatarId
                );
                if (response.status !== 'ok') return;
                const { json } = response;
                if (cancelled || userDialog.value.id !== userId || observedAvatarId.value !== avatarId) return;
                const observedAuthorId = avatarStore.cachedAvatars.get(avatarId)?.authorId;
                if (
                    json?.id === avatarId &&
                    json.releaseStatus === 'public' &&
                    (!observedAuthorId || json.authorId === observedAuthorId)
                ) {
                    verifiedObservedAvatar.value = json;
                }
            } catch {
                // An unavailable or private avatar keeps the profile's existing fallback.
            }
        },
        { immediate: true }
    );
    watch(
        [() => userDialog.value.id, isPresentInGameLog, loggedAvatarName, observedAvatarId],
        async ([userId, isPresent, currentLogName, photonAvatarId], _previous, onCleanup) => {
            if (!photonAvatarId) verifiedObservedAvatar.value = null;
            if (
                !isPresent ||
                photonAvatarId ||
                typeof AppApi === 'undefined' ||
                typeof AppApi.GetObservedAvatarLogData !== 'function'
            )
                return;

            let cancelled = false;
            onCleanup(() => (cancelled = true));
            try {
                const isCancelled = () =>
                    cancelled ||
                    userDialog.value.id !== userId ||
                    !isPresentInGameLog.value ||
                    !!observedAvatarId.value;
                let observation = JSON.parse(await AppApi.GetObservedAvatarLogData(userDialog.value.ref.displayName));
                if (
                    !observation.avatarAuthorName &&
                    (observation.avatarName || currentLogName) &&
                    observation.avatarIds?.length === 0 &&
                    !isCancelled()
                ) {
                    await new Promise((resolve) => setTimeout(resolve, 4_000));
                    if (isCancelled()) return;
                    observation = JSON.parse(await AppApi.GetObservedAvatarLogData(userDialog.value.ref.displayName));
                }
                const name = (observation.avatarName || currentLogName || '').normalize('NFKC').trim();
                if (!name || !Array.isArray(observation.avatarIds)) return;

                const authorName = observation.avatarAuthorName?.normalize('NFKC').trim();
                if (authorName && !isCancelled()) {
                    const users = await observedAvatarRequester.run(
                        () => userRequest.getUsers({ n: 50, offset: 0, search: authorName }),
                        isCancelled
                    );
                    if (users.status === 'cancelled' || users.status === 'rate_limited') return;
                    const creators = Array.isArray(users.json)
                        ? users.json.filter((user) => user.displayName?.normalize('NFKC').trim() === authorName)
                        : [];
                    if (users.status === 'ok' && creators.length === 1 && users.json.length < 50 && !isCancelled()) {
                        const creatorId = creators[0].id;
                        const candidates = new Set();
                        for (const providerUrl of new Set(avatarProviderStore.avatarRemoteDatabaseProviderList)) {
                            const avatars = await observedAvatarRequester.run(
                                async () => ({
                                    json: await lookupAvatarsByAuthor(providerUrl, creatorId, {
                                        silent: true,
                                        honorRateLimit: true
                                    })
                                }),
                                isCancelled
                            );
                            if (avatars.status === 'cancelled' || avatars.status === 'rate_limited') return;
                            if (avatars.status !== 'ok' || !Array.isArray(avatars.json)) continue;
                            for (const avatar of avatars.json) {
                                if (
                                    avatar.id &&
                                    avatar.authorId === creatorId &&
                                    avatar.releaseStatus === 'public' &&
                                    avatar.name?.normalize('NFKC').trim() === name
                                )
                                    candidates.add(avatar.id);
                            }
                        }
                        if (candidates.size === 1 && !isCancelled()) {
                            const candidateId = [...candidates][0];
                            const detail = await observedAvatarRequester.getAvatar(candidateId, isCancelled);
                            if (detail.status === 'cancelled' || detail.status === 'rate_limited') return;
                            const avatar = detail.json;
                            if (
                                detail.status === 'ok' &&
                                !isCancelled() &&
                                avatar?.id === candidateId &&
                                avatar.authorId === creatorId &&
                                avatar.releaseStatus === 'public' &&
                                avatar.name?.normalize('NFKC').trim() === name
                            ) {
                                verifiedObservedAvatar.value = avatar;
                                return;
                            }
                        }
                    }
                }

                const avatarIds = [...new Set(observation.avatarIds)]
                    .filter((id) => /^avtr_[0-9a-f-]{36}$/i.test(id))
                    .slice(-20);
                const matches = [];
                let completed = true;
                for (const avatarId of avatarIds) {
                    const response = await observedAvatarRequester.getAvatar(avatarId, isCancelled);
                    if (response.status === 'cancelled' || response.status === 'rate_limited') {
                        completed = false;
                        break;
                    }
                    const avatar = response.status === 'ok' ? response.json : null;
                    if (
                        avatar?.id === avatarId &&
                        avatar.releaseStatus === 'public' &&
                        avatar.name?.normalize('NFKC').trim() === name
                    ) {
                        matches.push(avatar);
                        if (matches.length > 1) break;
                    }
                }
                if (cancelled || userDialog.value.id !== userId || !isPresentInGameLog.value || observedAvatarId.value)
                    return;
                if (completed && matches.length === 1) verifiedObservedAvatar.value = matches[0];
            } catch {
                // Keep the existing profile fallback when local observations are unavailable.
            }
        },
        { immediate: true }
    );
    const {
        toggleSharedConnectionsOptOut,
        toggleDiscordFriendsOptOut,
        toggleAgeVerificationVisibility,
        toggleAvatarCopying,
        toggleAllowBooping
    } = useUserStore();

    const isVrcPlusUser = computed(() =>
        Boolean(
            userDialog.value.ref?.$isVRCPlus ||
            userDialog.value.publicProfileRef?.hasVrcPlus ||
            (userDialog.value.id === currentUser.value.id && isLocalUserVrcPlusSupporter.value)
        )
    );

    const profileEffectId = computed(
        () => userDialog.value.publicProfileRef?.profileEffect ?? userDialog.value.ref?.profileEffect ?? ''
    );
    const profileIconFrameId = computed(
        () => userDialog.value.publicProfileRef?.iconFrame ?? userDialog.value.ref?.iconFrame ?? ''
    );
    const { showFullscreenImageDialog } = useGalleryStore();
    const { userImage, userStatusClass } = useUserDisplay();
    const { showEditProfileDialog } = useUserStore();

    const profileImageError = ref(false);
    const userIconError = ref(false);

    watch(
        [() => userDialog.value.id, () => userDialog.value.publicProfileRef?.iconUrl],
        async ([userId, iconUrl]) => {
            hasAvatarSet.value = false;
            // check if image is from an avatar
            const avatarInfo = await getAvatarName(iconUrl);
            if (userId === userDialog.value.id && iconUrl === userDialog.value.publicProfileRef?.iconUrl) {
                hasAvatarSet.value = Boolean(avatarInfo.ownerId);
            }
        },
        { immediate: true }
    );

    watch(
        () => userDialog.value.id,
        () => {
            profileImageError.value = false;
            userIconError.value = false;
        },
        { immediate: true }
    );

    const getUserStateText = props.getUserStateText;
    const copyUserDisplayName = props.copyUserDisplayName;
    const toggleBadgeVisibility = props.toggleBadgeVisibility;
    const toggleBadgeShowcased = props.toggleBadgeShowcased;
    const userDialogCommand = props.userDialogCommand;
</script>
