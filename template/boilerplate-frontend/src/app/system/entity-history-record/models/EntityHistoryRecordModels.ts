import {EntityChangeAction} from "@shared/controller-proxies/controller-proxies";

export enum EntityHistoryRecordValueKind {
	Text,
	Presence
}

export interface IEntityHistoryRecordPropertyOption {
	textKey: string;
	valueKind?: EntityHistoryRecordValueKind;
}

export interface IEntityHistoryRecordPropertyChange {
	propertyName: string;
	oldValue?: unknown;
	newValue?: unknown;
}

export interface IEntityHistoryRecordItem {
	id: number;
	action: EntityChangeAction;
	dateTime: Date;
	userId?: number;
	userFullName?: string;
	userImageUrl?: string;
	propertyChanges: IEntityHistoryRecordPropertyChange[];
}