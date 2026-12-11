export interface IAppConfig {
	backendApiUrl: string;
}

export const appConfig: IAppConfig = {
	backendApiUrl: ""
};

export async function loadAppConfig(): Promise<void> {
	const response = await fetch("assets/app-config.json", {cache: "no-store"});
	if (!response.ok) {
		throw new Error(`The application configuration could not be loaded. Status: ${response.status}`);
	}

	const body = await response.json();
	Object.assign(appConfig, body as IAppConfig);
}