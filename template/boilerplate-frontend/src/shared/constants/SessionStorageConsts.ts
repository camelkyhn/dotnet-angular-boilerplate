export class SessionStorageConsts {
	static readonly AccessTokenKey: string = "Boilerplate.AuthToken";
	static readonly CurrentUserInformationKey: string = "Boilerplate.CurrentUserInformation";
	// #if EXTERNAL_LOGIN
	static readonly ExternalLoginReturnUrlKey: string = "Boilerplate.ExternalLoginReturnUrl";
	static readonly ExternalLoginRememberMeKey: string = "Boilerplate.ExternalLoginRememberMe";
	// #endif
}