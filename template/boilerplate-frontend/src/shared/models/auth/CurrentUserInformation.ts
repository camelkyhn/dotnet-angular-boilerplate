export class CurrentUserInformation {
	userId?: number;
	userEmail: string;
	userName: string;
	permissions: string[] = [];
	// #if IMPERSONATION
	impersonatorId?: number;
	impersonatorName?: string;
	// #endif
}