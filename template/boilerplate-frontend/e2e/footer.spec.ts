import {test, expect, Locator} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

function contrastAgainstFooter(element: Locator): Promise<number> {
	return element.evaluate(node => {
		const parse = (color: string) => color.match(/[\d.]+/g).map(Number);
		const luminance = (rgb: number[]) => {
			const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
			return 0.2126 * r + 0.7152 * g + 0.0722 * b;
		};
		const background = parse(getComputedStyle(node.closest("footer")).backgroundColor).slice(0, 3);
		const [r, g, b, alpha = 1] = parse(getComputedStyle(node).color);
		const foreground = [r, g, b].map((value, index) => value * alpha + background[index] * (1 - alpha));
		const lighter = Math.max(luminance(foreground), luminance(background));
		const darker = Math.min(luminance(foreground), luminance(background));
		return (lighter + 0.05) / (darker + 0.05);
	});
}

test.describe("footer", () => {

	test.beforeEach(async ({page}) => {
		await serveLocalizationDictionary(page);
	});

	test("credits GeoNames with links to the source and the license in both languages", async ({page}) => {
		await page.goto("/Showcase");
		const attribution = page.getByTestId("footer-geonames-attribution");
		await attribution.scrollIntoViewIfNeeded();

		await expect(attribution).toHaveText("Geographic data: GeoNames (CC BY 4.0), adapted");
		const source = attribution.getByRole("link", {name: "GeoNames"});
		const license = attribution.getByRole("link", {name: "CC BY 4.0"});
		await expect(source).toHaveAttribute("href", "https://www.geonames.org/");
		await expect(license).toHaveAttribute("href", "https://creativecommons.org/licenses/by/4.0/");
		for (const link of [source, license]) {
			await expect(link).toHaveAttribute("target", "_blank");
			await expect(link).toHaveAttribute("rel", "noopener noreferrer");
		}

		await page.locator("nav .dropdown-toggle").click();
		await page.getByRole("button", {name: "Türkçe"}).click();
		await expect(attribution).toHaveText("Coğrafi veriler: GeoNames (CC BY 4.0), uyarlanmıştır");
	});

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
			test(`the attribution is readable in the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const problems: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						problems.push(message.text());
					}
				});
				await page.emulateMedia({colorScheme});
				await page.setViewportSize(viewport);
				await page.goto("/Showcase");
				const attribution = page.getByTestId("footer-geonames-attribution");
				await attribution.scrollIntoViewIfNeeded();
				await expect(attribution).toBeVisible();

				let contrast = await contrastAgainstFooter(attribution);
				expect(contrast).toBeGreaterThanOrEqual(4.5);
				const links = await attribution.getByRole("link").all();
				for (const link of links) {
					contrast = await contrastAgainstFooter(link);
					expect(contrast).toBeGreaterThanOrEqual(4.5);
				}

				const box = await attribution.boundingBox();
				expect(box.x + box.width).toBeLessThanOrEqual(viewport.width);
				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);

				await page.locator("footer").screenshot({path: `e2e/screenshots/footer-${colorScheme}-${viewport.name}.png`});
				expect(problems).toEqual([]);
			});
		}
	}
});