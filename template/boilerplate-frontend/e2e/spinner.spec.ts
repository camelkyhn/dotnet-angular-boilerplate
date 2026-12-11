import {test, expect, Page, Locator} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const PAGE_OVERLAY = "app-spinner-overlay.ui-spinner-overlay-host-page > .ui-spinner-overlay";
const LOCAL_OVERLAY = "[data-testid='spinner-card'] .ui-spinner-overlay";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto("/Showcase");
	await expect(page.getByTestId("section-spinner")).toBeVisible();
}

async function box(locator: Locator) {
	const result = await locator.boundingBox();
	expect(result).not.toBeNull();
	return result;
}

async function contrastRatios(overlay: Locator): Promise<{text: number, spinner: number}> {
	return overlay.evaluate(node => {
		const channels = (color: string) => color.match(/[\d.]+/g).map(Number);
		const background = channels(getComputedStyle(node).backgroundColor);
		const body = channels(getComputedStyle(document.body).backgroundColor);
		const alpha = background[3] ?? 1;
		const composite = background.slice(0, 3).map((channel, index) => channel * alpha + body[index] * (1 - alpha));
		const luminance = (rgb: number[]) => {
			const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
			return 0.2126 * r + 0.7152 * g + 0.0722 * b;
		};
		const ratio = (foreground: number[]) => (Math.max(luminance(foreground), luminance(composite)) + 0.05) / (Math.min(luminance(foreground), luminance(composite)) + 0.05);
		return {
			text: ratio(channels(getComputedStyle(node).color)),
			spinner: ratio(channels(getComputedStyle(node.querySelector(".spinner-border")).color))
		};
	});
}

test.describe("spinner", () => {

	test("the page service covers the viewport until every operation completes", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("spinner-page").click();

		const overlay = page.locator(PAGE_OVERLAY);
		await expect(overlay).toBeVisible();
		await expect(overlay).toHaveAttribute("role", "status");
		await expect(overlay).toContainText("Loading the page...");
		await expect(page.locator("app-root > div").first()).toHaveAttribute("inert", "");
		const overlayBox = await box(overlay);
		const viewport = page.viewportSize();
		expect(overlayBox.x).toBe(0);
		expect(overlayBox.y).toBe(0);
		expect(overlayBox.width).toBe(viewport.width);
		expect(overlayBox.height).toBe(viewport.height);

		await page.waitForTimeout(750);
		await expect(overlay).toBeVisible();
		await expect(overlay).toHaveCount(0);
		await expect(page.locator("app-root > div[inert]")).toHaveCount(0);
	});

	test("the directive covers only its host and restores interaction after the leave animation", async ({page}) => {
		await openShowcase(page);
		const card = page.getByTestId("spinner-card");
		await card.scrollIntoViewIfNeeded();
		const initialBox = await box(card);
		await page.getByTestId("spinner-local").click();

		const overlay = page.locator(LOCAL_OVERLAY);
		await expect(overlay).toBeVisible();
		await expect(overlay).toContainText("Saving the card...");
		await expect(card).toHaveAttribute("aria-busy", "true");
		await expect(card.locator(".card-body")).toHaveAttribute("inert", "");
		await expect(page.locator(PAGE_OVERLAY)).toHaveCount(0);
		await card.scrollIntoViewIfNeeded();
		const activeCardBox = await box(card);
		expect({width: activeCardBox.width, height: activeCardBox.height}).toEqual({width: initialBox.width, height: initialBox.height});
		const borders = await card.evaluate(node => {
			const style = getComputedStyle(node);
			return {left: parseFloat(style.borderLeftWidth), right: parseFloat(style.borderRightWidth), top: parseFloat(style.borderTopWidth), bottom: parseFloat(style.borderBottomWidth)};
		});
		const overlayBox = await box(overlay);
		expect(overlayBox).toEqual({
			x: activeCardBox.x + borders.left,
			y: activeCardBox.y + borders.top,
			width: activeCardBox.width - borders.left - borders.right,
			height: activeCardBox.height - borders.top - borders.bottom
		});

		await expect(overlay).toHaveCount(0);
		await expect(card).toHaveAttribute("aria-busy", "false");
		await expect(card.locator(".card-body")).not.toHaveAttribute("inert");
		const cardBox = await box(card);
		expect(cardBox).toEqual(activeCardBox);
	});

	test("reduced motion disables the overlay and spinner animations", async ({page}) => {
		await page.emulateMedia({reducedMotion: "reduce"});
		await openShowcase(page);
		await page.getByTestId("spinner-local").click();

		const overlay = page.locator(LOCAL_OVERLAY);
		await expect(overlay).toBeVisible();
		await expect(overlay).toHaveCSS("animation-name", "none");
		await expect(overlay.locator(".spinner-border")).toHaveCSS("animation-name", "none");
		await expect(overlay).toHaveCount(0);
	});

	for (const theme of ["light", "dark"] as const) {
		for (const device of ["desktop", "phone"] as const) {
			test(`the overlays are readable in the ${theme} theme on ${device}`, async ({page}) => {
				const browserMessages: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						browserMessages.push(message.text());
					}
				});
				await page.setViewportSize(device === "desktop" ? {width: 1440, height: 900} : {width: 390, height: 844});
				await page.emulateMedia({colorScheme: theme});
				await openShowcase(page);
				await page.getByTestId("spinner-local").click();
				const localOverlay = page.locator(LOCAL_OVERLAY);
				await expect(localOverlay).toBeVisible();
				await expect(localOverlay).toHaveCSS("opacity", "1");
				const localContrast = await contrastRatios(localOverlay);
				expect(localContrast.text).toBeGreaterThanOrEqual(4.5);
				expect(localContrast.spinner).toBeGreaterThanOrEqual(3);
				await page.screenshot({path: `e2e/screenshots/spinner-local-${theme}-${device}.png`});
				await expect(localOverlay).toHaveCount(0);

				await page.getByTestId("spinner-page").click();
				const pageOverlay = page.locator(PAGE_OVERLAY);
				await expect(pageOverlay).toBeVisible();
				await expect(pageOverlay).toHaveCSS("opacity", "1");
				const pageContrast = await contrastRatios(pageOverlay);
				expect(pageContrast.text).toBeGreaterThanOrEqual(4.5);
				expect(pageContrast.spinner).toBeGreaterThanOrEqual(3);
				await page.screenshot({path: `e2e/screenshots/spinner-page-${theme}-${device}.png`});
				await expect(pageOverlay).toHaveCount(0);
				expect(browserMessages).toEqual([]);
			});
		}
	}
});