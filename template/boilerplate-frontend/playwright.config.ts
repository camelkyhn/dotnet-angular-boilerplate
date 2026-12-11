import {defineConfig} from "@playwright/test";

const port = Number(process.env["PORT"] ?? 4200);

export default defineConfig({
	testDir: "./e2e",
	timeout: 60000,
	fullyParallel: false,
	workers: 1,
	reporter: [["list"]],
	use: {
		baseURL: `https://localhost:${port}`,
		ignoreHTTPSErrors: true,
		channel: "msedge",
		headless: true,
		colorScheme: process.env["COLOR_SCHEME"] === "dark" ? "dark" : "light",
		viewport: {width: 1440, height: 900}
	},
	webServer: {
		command: `node scripts/serve.mjs --port ${port}`,
		url: `https://localhost:${port}`,
		ignoreHTTPSErrors: true,
		reuseExistingServer: true,
		timeout: 180000
	}
});