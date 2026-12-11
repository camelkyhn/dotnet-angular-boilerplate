export interface IListItem<T> {
	data: T;
	trackingKey: string | number;
	label: string;
	iconClassName?: string;
	avatarImageUrl?: string;
	avatarName?: string;
	children?: IListItem<T>[];
	isExpanded?: boolean;
	isSelected?: boolean;
	isSelectable?: boolean;
}

export interface IListItemTemplateContext<T> {
	item: IListItem<T>;
	data: T;
}
