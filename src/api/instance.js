import { useLastKnownPresenceStore } from '../addons/lastKnownPresence/store';
import { toast } from 'vue-sonner';

import { i18n } from '../plugins/i18n';
import { request } from '../services/request';
import { useInstanceStore } from '../stores';

const instanceReq = {
    getInstanceCount() {
        return request('instances/count', { method: 'GET' }).then((json) => ({
            json
        }));
    },

    updateInstance(params) {
        const { location, ...body } = params;
        return request(`instances/${location}`, {
            method: 'PUT',
            params: body
        }).then((json) => ({
            json,
            params,
            ref: useInstanceStore().applyInstance(json)
        }));
    },

    /**
     * @type {import('../types/api/instance').GetInstance}
     */
    getInstance(params) {
        const instanceStore = useInstanceStore();
        return request(`instances/${params.worldId}:${params.instanceId}`, {
            method: 'GET'
        }).then((json) => {
            const args = {
                json,
                params
            };
            useLastKnownPresenceStore().onInstanceResponse(
                `${params.worldId}:${params.instanceId}`,
                json
            );
            args.ref = instanceStore.applyInstance(json);
            return args;
        });
    },

    /**
     * @type {import('../types/api/instance').CreateInstance}
     */
    createInstance(params) {
        const instanceStore = useInstanceStore();
        return request('instances', {
            method: 'POST',
            params
        }).then((json) => {
            const args = {
                json,
                params
            };
            args.ref = instanceStore.applyInstance(json);
            return args;
        });
    },

    /**
     * @type {import('../types/api/instance').GetInstanceShortName}
     */
    getInstanceShortName(instance) {
        const params = {};
        if (instance.shortName) {
            params.shortName = instance.shortName;
        }
        return request(
            `instances/${instance.worldId}:${instance.instanceId}/shortName`,
            {
                method: 'GET',
                params
            }
        ).then((json) => {
            const args = {
                json,
                instance,
                params
            };
            return args;
        });
    },

    /**
     * @param {{ shortName: string }} params
     * @returns {Promise<{json: any, params}>}
     */
    getInstanceFromShortName(params) {
        const instanceStore = useInstanceStore();
        return request(`instances/s/${params.shortName}`, {
            method: 'GET'
        }).then((json) => {
            const args = {
                json,
                params
            };
            args.ref = instanceStore.applyInstance(json);
            return args;
        });
    },

    /**
     * Send invite to current user.
     * @param {{ worldId: string, instanceId: string, shortName?: string }} instance
     * @returns {Promise<{instance, json: any, params}>}
     */
    selfInvite(instance) {
        /**
         * @type {{ shortName?: string }}
         */
        const params = {};
        if (instance.shortName) {
            params.shortName = instance.shortName;
        }
        return request(
            `invite/myself/to/${instance.worldId}:${instance.instanceId}`,
            {
                method: 'POST',
                params
            }
        )
            .then((json) => {
                return {
                    json,
                    instance,
                    params
                };
            })
            .catch((err) => {
                if (err?.error?.message) {
                    toast.error(err.error.message);
                    throw err;
                }
                toast.error(i18n.global.t('message.instance.not_allowed'));
                throw err;
            });
    },

    /**
     * Send instance announcement
     * @type {import('../types/api/instance').InstanceAnnouncement}
     */
    instanceAnnouncement(params) {
        return request(`instances/${params.location}/announce`, {
            method: 'POST',
            params
        }).then((json) => {
            return {
                json,
                params
            };
        });
    },

    /**
     * Instance categories and vibes
     * @returns {Promise<{json: {categories: object[], vibes: object[]}}>}
     */
    getInstanceOptions() {
        return request('instanceOptions', {
            method: 'GET'
        }).then((json) => {
            return {
                json
            };
        });
    }
};

export default instanceReq;
