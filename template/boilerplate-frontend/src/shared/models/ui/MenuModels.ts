export interface IMenuItem {
	name: string;
	iconClassName: string;
	route?: string;
	permission?: string;
	isAnonymousOnly?: boolean;
	isHiddenWhenRegistrationIsClosed?: boolean;
	children?: IMenuItem[];
}
