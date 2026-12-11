import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const TOGGLE = "nav .navbar-theme-toggle";

async function openPage(page: Page, path: string = "/Showcase"): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.abort());
	await page.goto(path);
	await expect(page.locator(TOGGLE)).toBeVisible();
}

function getTheme(page: Page): Promise<string> {
	return page.evaluate(() => document.documentElement.getAttribute("data-bs-theme"));
}

function getSavedTheme(page: Page): Promise<string> {
	return page.evaluate(() => localStorage.getItem("theme"));
}

test.describe("theme", () => {

	test("the first visit follows a light system theme", async ({page}) => {
		await page.emulateMedia({colorScheme: "light"});
		await openPage(page);

		await expect.poll(() => getTheme(page)).toBe("light");
		await expect(page.locator(`${TOGGLE} .ti-moon`)).toBeVisible();
		await expect(page.locator(TOGGLE)).toHaveAttribute("aria-label", "Switch to dark theme");
		await expect(page.locator(TOGGLE)).not.toHaveAttribute("title");
		await page.locator(TOGGLE).hover();
		await expect(page.locator(".tooltip.ui-tooltip")).toHaveText("Switch to dark theme");
		const savedTheme = await getSavedTheme(page);
		expect(savedTheme).toBeNull();
	});

	test("the first visit follows a dark system theme", async ({page}) => {
		await page.emulateMedia({colorScheme: "dark"});
		await openPage(page);

		await expect.poll(() => getTheme(page)).toBe("dark");
		await expect(page.locator(`${TOGGLE} .ti-sun`)).toBeVisible();
		await expect(page.locator(TOGGLE)).toHaveAttribute("aria-label", "Switch to light theme");
		await expect(page.locator("body")).toHaveCSS("background-color", "rgb(33, 37, 41)");
	});

	test("the theme is applied before the application starts", async ({page}) => {
		await page.emulateMedia({colorScheme: "dark"});
		await page.route("**/main*.js", route => route.abort());
		await page.goto("/Showcase");

		await expect.poll(() => getTheme(page)).toBe("dark");
		await expect(page.locator(TOGGLE)).toHaveCount(0);
	});

	test("the toggle switches the theme and keeps it after a reload", async ({page}) => {
		await page.emulateMedia({colorScheme: "light"});
		await openPage(page);

		await page.locator(TOGGLE).click();
		await expect.poll(() => getTheme(page)).toBe("dark");
		await expect(page.locator(`${TOGGLE} .ti-sun`)).toBeVisible();
		await expect(page.locator(TOGGLE)).toHaveAttribute("aria-label", "Switch to light theme");
		let savedTheme = await getSavedTheme(page);
		expect(savedTheme).toBe(JSON.stringify("dark"));
		await expect(page.locator("body")).toHaveCSS("background-color", "rgb(33, 37, 41)");

		await page.reload();
		await expect(page.locator(`${TOGGLE} .ti-sun`)).toBeVisible();
		await expect.poll(() => getTheme(page)).toBe("dark");

		await page.locator(TOGGLE).click();
		await expect.poll(() => getTheme(page)).toBe("light");
		savedTheme = await getSavedTheme(page);
		expect(savedTheme).toBe(JSON.stringify("light"));
		await expect(page.locator("body")).toHaveCSS("background-color", "rgb(255, 255, 255)");
	});

	test("a saved theme wins over the system theme", async ({page}) => {
		await page.emulateMedia({colorScheme: "dark"});
		await page.addInitScript(() => localStorage.setItem("theme", JSON.stringify("light")));
		await openPage(page);

		await expect.poll(() => getTheme(page)).toBe("light");
	});

	test("an invalid saved theme falls back to the system theme", async ({page}) => {
		await page.emulateMedia({colorScheme: "dark"});
		await page.addInitScript(() => localStorage.setItem("theme", "{broken"));
		await openPage(page);

		await expect.poll(() => getTheme(page)).toBe("dark");
		await page.locator(TOGGLE).click();
		const savedTheme = await getSavedTheme(page);
		expect(savedTheme).toBe(JSON.stringify("light"));
	});

	test("a system theme change is followed until a theme is chosen", async ({page}) => {
		await page.emulateMedia({colorScheme: "light"});
		await openPage(page);

		await page.emulateMedia({colorScheme: "dark"});
		await expect.poll(() => getTheme(page)).toBe("dark");
		await expect(page.locator(`${TOGGLE} .ti-sun`)).toBeVisible();

		await page.locator(TOGGLE).click();
		await expect.poll(() => getTheme(page)).toBe("light");
		await page.emulateMedia({colorScheme: "light"});
		await page.emulateMedia({colorScheme: "dark"});
		await page.waitForTimeout(300);
		await expect.poll(() => getTheme(page)).toBe("light");
	});

	test("resizing the window during a system theme transition keeps the theme without errors", async ({page}) => {
		const pageErrors: string[] = [];
		page.on("pageerror", error => pageErrors.push(error.message));
		await page.emulateMedia({colorScheme: "light", reducedMotion: "no-preference"});
		await openPage(page);

		for (const [width, theme] of [[375, "dark"], [1440, "light"], [375, "dark"]] as const) {
			await page.emulateMedia({colorScheme: theme, reducedMotion: "no-preference"});
			await page.setViewportSize({width, height: 740});
			await expect.poll(() => getTheme(page)).toBe(theme);
		}

		await page.waitForTimeout(500);
		expect(pageErrors).toEqual([]);
	});

	test("the toggle works with the keyboard", async ({page}) => {
		await page.emulateMedia({colorScheme: "light"});
		await openPage(page);

		await page.locator(TOGGLE).focus();
		await page.keyboard.press("Enter");
		await expect.poll(() => getTheme(page)).toBe("dark");
		await page.keyboard.press("Space");
		await expect.poll(() => getTheme(page)).toBe("light");
		await expect(page.locator(TOGGLE)).toBeFocused();
	});

	test("the toggle sits next to the language selector with the same height", async ({page}) => {
		await page.setViewportSize({width: 375, height: 700});
		await openPage(page);

		const toggle = await page.locator(TOGGLE).boundingBox();
		const language = await page.locator("nav .dropdown-toggle").boundingBox();
		expect(toggle.x + toggle.width).toBeLessThan(language.x);
		expect(language.x - (toggle.x + toggle.width)).toBeLessThan(12);
		expect(Math.abs(toggle.height - language.height)).toBeLessThan(1);
		expect(Math.abs(toggle.y - language.y)).toBeLessThan(1);
	});

	test("the toggle is translated", async ({page}) => {
		await page.emulateMedia({colorScheme: "light"});
		await page.addInitScript(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await openPage(page);

		await expect(page.locator(TOGGLE)).toHaveAttribute("aria-label", "Koyu temaya geç");
		await page.locator(TOGGLE).click();
		await expect(page.locator(TOGGLE)).toHaveAttribute("aria-label", "Açık temaya geç");
	});

	test("the close button of a toast matches the toast and not the page theme", async ({page}) => {
		await page.emulateMedia({colorScheme: "dark"});
		await openPage(page);

		await page.getByTestId("toast-warning").click();
		await page.getByTestId("toast-success").click();

		await expect(page.locator(".toast.bg-warning .btn-close")).toHaveAttribute("data-bs-theme", "light");
		await expect(page.locator(".toast.bg-success .btn-close")).toHaveAttribute("data-bs-theme", "dark");
		await expect(page.locator(".toast.bg-warning .btn-close")).toHaveCSS("filter", "none");
		await expect(page.locator(".toast.bg-success .btn-close")).not.toHaveCSS("filter", "none");
	});

	test("the footer stays dark with readable links in both themes", async ({page}) => {
		for (const colorScheme of ["light", "dark"] as const) {
			await page.emulateMedia({colorScheme});
			await openPage(page, "/Home/Index");

			const footer = page.locator("footer");
			await expect(footer).toHaveAttribute("data-bs-theme", "dark");
			await expect(footer).toHaveCSS("background-color", "rgb(33, 37, 41)");
			const link = footer.locator("a", {hasText: "Privacy"});
			await expect(link).toHaveCSS("color", /rgba\(248, 249, 250, 0\.75\)/);
		}
	});

	test("screenshots", async ({page}) => {
		for (const colorScheme of ["light", "dark"] as const) {
			await page.emulateMedia({colorScheme});
			await page.setViewportSize({width: 1440, height: 900});
			await openPage(page);
			await page.mouse.move(0, 0);
			await page.waitForTimeout(400);
			await page.screenshot({path: `e2e/screenshots/theme-${colorScheme}.png`});

			await page.setViewportSize({width: 375, height: 700});
			await page.waitForTimeout(400);
			await page.screenshot({path: `e2e/screenshots/theme-${colorScheme}-phone.png`});
		}
	});
});
