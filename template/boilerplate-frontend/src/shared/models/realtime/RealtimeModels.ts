import {EntityChangeAction} from "@shared/controller-proxies/controller-proxies";

export interface IEntityChangeDto<TKey> {
	entityId: TKey;
	action: EntityChangeAction;
}