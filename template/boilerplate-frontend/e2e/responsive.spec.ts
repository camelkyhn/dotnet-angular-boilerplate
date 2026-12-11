import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const PHONE_WIDTH = 390;

test.use({viewport: {width: PHONE_WIDTH, height: 844}, isMobile: true, hasTouch: true});

async function openPage(page: Page, url: string): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto(url);
	await expect(page.locator("footer")).toBeVisible();
}

async function getDocumentWidth(page: Page): Promise<number> {
	return page.evaluate(() => document.documentElement.scrollWidth);
}

test.describe("responsive layout on a phone", () => {

	for (const url of ["/Home/Index", "/Home/Login", "/Showcase"]) {

		test(`${url} does not overflow the phone width`, async ({page}) => {
			await openPage(page, url);

			const documentWidth = await getDocumentWidth(page);
			expect(documentWidth).toBeLessThanOrEqual(PHONE_WIDTH);
		});
	}

	test("the menu button is inside the screen and opens the sidebar", async ({page}) => {
		await openPage(page, "/Home/Login");

		const menuButton = page.locator(".floating-action-button");
		const box = await menuButton.boundingBox();
		expect(box.x + box.width).toBeLessThanOrEqual(PHONE_WIDTH);

		await menuButton.click();
		await expect(page.locator("#offcanvas")).toHaveClass(/show/);
	});

	test("the footer columns fit the phone width", async ({page}) => {
		await openPage(page, "/Home/Index");

		const footerWidth = await page.locator("footer").evaluate(element => element.scrollWidth);
		expect(footerWidth).toBeLessThanOrEqual(PHONE_WIDTH);
	});

	test("opening a modal does not shift the page behind it", async ({page}) => {
		await openPage(page, "/Showcase");

		await page.getByTestId("modal-warning").click();
		await expect(page.locator(".modal.show")).toBeVisible();

		const paddingRight = await page.evaluate(() => document.body.style.paddingRight);
		expect(paddingRight).toBe("");
		const documentWidth = await getDocumentWidth(page);
		expect(documentWidth).toBeLessThanOrEqual(PHONE_WIDTH);
	});
});
