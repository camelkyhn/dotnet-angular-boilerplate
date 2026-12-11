import {test, expect, Page, Locator} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const TOOLTIP = ".tooltip.ui-tooltip";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto("/Showcase");
	await expect(page.getByTestId("section-tooltip")).toBeVisible();
}

function trigger(page: Page, name: string): Locator {
	return page.getByTestId(`tooltip-${name}`);
}

async function hoverTooltip(page: Page, name: string): Promise<Locator> {
	await trigger(page, name).scrollIntoViewIfNeeded();
	await trigger(page, name).hover();
	const tooltip = page.locator(TOOLTIP);
	await expect(tooltip).toHaveClass(/show/);
	return tooltip;
}

async function box(locator: Locator) {
	const result = await locator.boundingBox();
	expect(result).not.toBeNull();
	return result;
}

async function expectInsideViewport(page: Page, tooltip: Locator): Promise<void> {
	const viewport = page.viewportSize();
	const tooltipBox = await box(tooltip);
	expect(tooltipBox.x).toBeGreaterThanOrEqual(0);
	expect(tooltipBox.y).toBeGreaterThanOrEqual(0);
	expect(tooltipBox.x + tooltipBox.width).toBeLessThanOrEqual(viewport.width);
	expect(tooltipBox.y + tooltipBox.height).toBeLessThanOrEqual(viewport.height);
}

function contrastOf(element: Locator): Promise<number> {
	return element.evaluate(node => {
		const parse = (color: string) => color.match(/[\d.]+/g).slice(0, 3).map(Number);
		const luminance = (rgb: number[]) => {
			const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
			return 0.2126 * r + 0.7152 * g + 0.0722 * b;
		};
		const style = getComputedStyle(node);
		const foreground = luminance(parse(style.color));
		const background = luminance(parse(style.backgroundColor));
		return (Math.max(foreground, background) + 0.05) / (Math.min(foreground, background) + 0.05);
	});
}

test.describe("tooltip", () => {

	test("hovering shows the text after a short delay, links it to the element and removes it after leaving", async ({page}) => {
		await openShowcase(page);
		const auto = trigger(page, "auto");
		await expect(auto).not.toHaveAttribute("title");

		const tooltip = await hoverTooltip(page, "auto");

		await expect(tooltip).toHaveText("Shown where it fits");
		await expect(tooltip).toHaveAttribute("role", "tooltip");
		const id = await tooltip.getAttribute("id");
		await expect(auto).toHaveAttribute("aria-describedby", id);
		await page.mouse.move(0, 0);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);
		await expect(auto).not.toHaveAttribute("aria-describedby");
	});

	test("a fixed placement shows the tooltip on that side", async ({page}) => {
		await openShowcase(page);

		for (const side of ["top", "bottom", "left", "right"] as const) {
			const name = side;
			const tooltip = await hoverTooltip(page, name);
			await expect(tooltip).toHaveAttribute("data-popper-placement", side);
			const tooltipBox = await box(tooltip);
			const triggerBox = await box(trigger(page, name));
			if (side === "top") {
				expect(tooltipBox.y + tooltipBox.height).toBeLessThanOrEqual(triggerBox.y + 1);
			} else if (side === "bottom") {
				expect(tooltipBox.y).toBeGreaterThanOrEqual(triggerBox.y + triggerBox.height - 1);
			} else if (side === "left") {
				expect(tooltipBox.x + tooltipBox.width).toBeLessThanOrEqual(triggerBox.x + 1);
			} else {
				expect(tooltipBox.x).toBeGreaterThanOrEqual(triggerBox.x + triggerBox.width - 1);
			}
			await page.mouse.move(0, 0);
			await expect(page.locator(TOOLTIP)).toHaveCount(0);
		}
	});

	test("the automatic placement keeps the tooltip on the screen at the right and bottom edges", async ({page}) => {
		await page.setViewportSize({width: 800, height: 700});
		await openShowcase(page);

		const edgeTooltip = await hoverTooltip(page, "edge");
		await expectInsideViewport(page, edgeTooltip);
		await expect(edgeTooltip).not.toHaveAttribute("data-popper-placement", "right");
		await page.mouse.move(0, 0);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);

		await trigger(page, "auto").evaluate(element => window.scrollBy(0, element.getBoundingClientRect().bottom - window.innerHeight + 2));
		await trigger(page, "auto").hover();
		const bottomTooltip = page.locator(TOOLTIP);
		await expect(bottomTooltip).toHaveClass(/show/);
		await expect(bottomTooltip).toHaveAttribute("data-popper-placement", "top");
		await expectInsideViewport(page, bottomTooltip);
	});

	for (const colorScheme of ["light", "dark"] as const) {
		test(`the default colors follow the ${colorScheme} theme with a readable contrast`, async ({page}) => {
			await page.emulateMedia({colorScheme});
			await openShowcase(page);
			const tooltip = await hoverTooltip(page, "auto");
			const inner = tooltip.locator(".tooltip-inner");

			const colors = await inner.evaluate(node => {
				const style = getComputedStyle(node);
				const probe = document.createElement("div");
				probe.style.color = "var(--bs-emphasis-color)";
				probe.style.backgroundColor = "var(--bs-body-bg)";
				document.body.append(probe);
				const expected = {background: getComputedStyle(probe).color, text: getComputedStyle(probe).backgroundColor};
				probe.remove();
				return {background: style.backgroundColor, text: style.color, expected};
			});
			expect(colors.background).toBe(colors.expected.background);
			expect(colors.text).toBe(colors.expected.text);
			const contrast = await contrastOf(inner);
			expect(contrast).toBeGreaterThanOrEqual(4.5);
		});
	}

	test("the colors can be configured", async ({page}) => {
		await openShowcase(page);
		const tooltip = await hoverTooltip(page, "colors");
		const inner = tooltip.locator(".tooltip-inner");

		await expect(inner).toHaveCSS("background-color", "rgb(25, 135, 84)");
		await expect(inner).toHaveCSS("color", "rgb(255, 255, 255)");
		const contrast = await contrastOf(inner);
		expect(contrast).toBeGreaterThanOrEqual(4.5);
	});

	test("html content is rendered only when it is enabled", async ({page}) => {
		await openShowcase(page);

		const htmlTooltip = await hoverTooltip(page, "html");
		await expect(htmlTooltip.locator("b")).toHaveText("Bold");
		await expect(htmlTooltip.locator("i")).toHaveText("italic");
		await expect(htmlTooltip.locator("a")).toHaveAttribute("href", "/Showcase");
		const color = await htmlTooltip.locator(".tooltip-inner").evaluate(node => getComputedStyle(node).color);
		await expect(htmlTooltip.locator("a")).toHaveCSS("color", color);
		await expect(htmlTooltip.locator("a")).toHaveCSS("text-decoration-line", "underline");
		await page.mouse.move(0, 0);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);

		const textTooltip = await hoverTooltip(page, "text");
		await expect(textTooltip.locator("b")).toHaveCount(0);
		await expect(textTooltip).toContainText("<b>Bold</b>");
	});

	test("unsafe html is sanitized and never runs", async ({page}) => {
		await openShowcase(page);

		const tooltip = await hoverTooltip(page, "sanitized");

		await expect(tooltip.locator("b")).toHaveText("Safe");
		await expect(tooltip.locator("script")).toHaveCount(0);
		await expect(tooltip.locator("[onerror]")).toHaveCount(0);
		const href = await tooltip.locator("a").getAttribute("href");
		expect(href ?? "").not.toContain("javascript:");
		await page.waitForTimeout(300);
		const isTooltipInjected = await page.evaluate(() => (window as unknown as {tooltipInjected?: boolean}).tooltipInjected);
		expect(isTooltipInjected).toBeUndefined();
	});

	test("long content stays on a phone screen and scrolls inside", async ({page}) => {
		await page.setViewportSize({width: 375, height: 740});
		await openShowcase(page);

		const tooltip = await hoverTooltip(page, "long");
		await expectInsideViewport(page, tooltip);
		const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
		expect(scrollWidth).toBeLessThanOrEqual(375);
		const isOverflowing = await tooltip.locator(".tooltip-inner").evaluate(node => node.scrollHeight > node.clientHeight);
		expect(isOverflowing).toBe(true);
	});

	test("the tooltip stays open while the pointer moves onto it and scrolls it", async ({page}) => {
		await page.setViewportSize({width: 1280, height: 600});
		await openShowcase(page);

		const tooltip = await hoverTooltip(page, "long");
		const inner = tooltip.locator(".tooltip-inner");
		const triggerBox = await box(trigger(page, "long"));
		const innerBox = await box(inner);
		const overlaps = innerBox.x < triggerBox.x + triggerBox.width && triggerBox.x < innerBox.x + innerBox.width
			&& innerBox.y < triggerBox.y + triggerBox.height && triggerBox.y < innerBox.y + innerBox.height;
		expect(overlaps).toBe(false);

		await page.mouse.move(innerBox.x + innerBox.width / 2, innerBox.y + innerBox.height / 2, {steps: 10});
		await page.waitForTimeout(400);
		await expect(tooltip).toHaveClass(/show/);
		await page.mouse.wheel(0, 300);
		await expect.poll(() => inner.evaluate(node => node.scrollTop)).toBeGreaterThan(0);

		await page.mouse.move(0, 0);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);
	});

	test("keyboard focus shows the tooltip and escape hides it", async ({page}) => {
		await openShowcase(page);
		await trigger(page, "auto").focus();

		await expect(page.locator(TOOLTIP)).toHaveClass(/show/);
		await page.keyboard.press("Escape");
		await expect(page.locator(TOOLTIP)).toHaveCount(0);
		await expect(trigger(page, "auto")).toBeFocused();
	});

	test("a mouse click does not leave the tooltip open after the pointer leaves", async ({page}) => {
		await openShowcase(page);
		await trigger(page, "auto").click();
		await expect(page.locator(TOOLTIP)).toHaveClass(/show/);

		await page.mouse.move(0, 0);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);
	});

	test("a long press shows the tooltip on a touch screen and a tap outside hides it", async ({browser}) => {
		const context = await browser.newContext({hasTouch: true, isMobile: true, viewport: {width: 375, height: 740}});
		const page = await context.newPage();
		await openShowcase(page);
		const auto = trigger(page, "auto");
		await auto.scrollIntoViewIfNeeded();
		const press = (type: string) => auto.dispatchEvent(type, {pointerType: "touch", bubbles: true});

		await press("pointerdown");
		await press("pointerup");
		await page.waitForTimeout(700);
		await expect(page.locator(TOOLTIP)).toHaveCount(0);

		await press("pointerdown");
		await expect(page.locator(TOOLTIP)).toHaveClass(/show/);
		await press("pointerup");
		await page.waitForTimeout(400);
		await expect(page.locator(TOOLTIP)).toHaveClass(/show/);

		await page.locator("h5").first().dispatchEvent("pointerdown", {pointerType: "touch", bubbles: true});
		await expect(page.locator(TOOLTIP)).toHaveCount(0);
		await context.close();
	});

	test("the data table and the select use the tooltip instead of the title", async ({page}) => {
		await openShowcase(page);
		const actionButton = page.locator(".data-table-tbody-row-action").first();
		await actionButton.scrollIntoViewIfNeeded();
		await expect(actionButton).not.toHaveAttribute("title");

		await actionButton.hover();
		await expect(page.locator(TOOLTIP)).toHaveClass(/show/);
		const ariaLabel = await actionButton.getAttribute("aria-label");
		await expect(page.locator(TOOLTIP)).toHaveText(ariaLabel);
	});

	for (const viewport of [{name: "desktop", width: 1280, height: 800}, {name: "phone", width: 375, height: 740}]) {
		test(`a data table cell tooltip opens above its content on a ${viewport.name}`, async ({page}) => {
			await page.setViewportSize(viewport);
			await openShowcase(page);
			const cells = page.locator(".data-table-tbody-row").first().locator("td[data-label]");

			for (const label of ["Text", "Progress", "Date and Time"]) {
				const content = cells.and(page.locator(`[data-label="${label}"]`)).locator(".data-table-cell-content");
				await content.scrollIntoViewIfNeeded();
				await content.hover();
				const tooltip = page.locator(TOOLTIP);
				await expect(tooltip).toHaveClass(/show/);
				await expect(tooltip).toHaveAttribute("data-popper-placement", "top");

				const contentBox = await box(content);
				const tooltipBox = await box(tooltip);
				const gap = contentBox.y - (tooltipBox.y + tooltipBox.height);
				expect(gap).toBeGreaterThanOrEqual(0);
				expect(gap).toBeLessThanOrEqual(12);
				expect(Math.abs((tooltipBox.x + tooltipBox.width / 2) - (contentBox.x + contentBox.width / 2))).toBeLessThanOrEqual(viewport.width === 375 ? contentBox.width : 1);

				await page.mouse.move(0, 0);
				await expect(tooltip).toHaveCount(0);
			}
		});
	}

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
			test(`screenshots in the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const problems: string[] = [];
				page.on("console", message => {
					if (["warning", "error"].includes(message.type())) {
						problems.push(message.text());
					}
				});
				page.on("pageerror", error => problems.push(error.message));
				await page.emulateMedia({colorScheme});
				await page.setViewportSize({width: viewport.width, height: viewport.height});
				await openShowcase(page);

				for (const name of ["html", "long"]) {
					const tooltip = await hoverTooltip(page, name);
					await page.waitForTimeout(400);
					await expectInsideViewport(page, tooltip);
					await page.screenshot({path: `e2e/screenshots/tooltip-${name}-${colorScheme}-${viewport.name}.png`});
					await page.mouse.move(0, 0);
					await expect(page.locator(TOOLTIP)).toHaveCount(0);
				}

				expect(problems).toEqual([]);
			});
		}
	}
});