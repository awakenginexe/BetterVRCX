import { defineAsyncComponent } from 'vue';

import Feed from '../../Feed/Feed.vue';
import FavoritesAvatar from '../../Favorites/FavoritesAvatar.vue';
import FavoritesFriend from '../../Favorites/FavoritesFriend.vue';
import FavoritesWorld from '../../Favorites/FavoritesWorld.vue';
import FriendList from '../../FriendList/FriendList.vue';
import FriendLog from '../../FriendLog/FriendLog.vue';
import ExploreInstances from '../../ExploreInstances/ExploreInstances.vue';
import FriendsLocations from '../../FriendsLocations/FriendsLocations.vue';
import GameLog from '../../GameLog/GameLog.vue';
import Moderation from '../../Moderation/Moderation.vue';
import MyAvatars from '../../MyAvatars/MyAvatars.vue';
import FoundAvatars from '../../FoundAvatars/FoundAvatars.vue';
import Notification from '../../Notifications/Notification.vue';
import PlayerList from '../../PlayerList/PlayerList.vue';
import Search from '../../Search/Search.vue';
import Tools from '../../Tools/Tools.vue';

export const panelComponentMap = {
    feed: Feed,
    'friends-locations': FriendsLocations,
    'explore-instances': ExploreInstances,
    'game-log': GameLog,
    'player-list': PlayerList,
    search: Search,
    'favorite-friends': FavoritesFriend,
    'favorite-worlds': FavoritesWorld,
    'favorite-avatars': FavoritesAvatar,
    'friend-log': FriendLog,
    'friend-list': FriendList,
    moderation: Moderation,
    notification: Notification,
    'my-avatars': MyAvatars,
    'found-avatars': FoundAvatars,
    'charts-instance': defineAsyncComponent(
        () => import('../../Charts/components/InstanceActivity.vue')
    ),
    'charts-mutual': defineAsyncComponent(
        () => import('../../Charts/components/MutualFriends.vue')
    ),
    'charts-hot-worlds': defineAsyncComponent(
        () => import('../../Charts/components/HotWorlds.vue')
    ),
    tools: Tools,
    'widget:feed': defineAsyncComponent(
        () => import('../widgets/FeedWidget.vue')
    ),
    'widget:game-log': defineAsyncComponent(
        () => import('../widgets/GameLogWidget.vue')
    ),
    'widget:instance': defineAsyncComponent(
        () => import('../widgets/InstanceWidget.vue')
    )
};

// The dashboard must continue to resolve every route and widget key stored in
// persisted layouts. Keep this derived export close to the registry for audit
// and test tooling without changing component loading behavior.
export const panelRegistryKeys = Object.freeze(Object.keys(panelComponentMap));
