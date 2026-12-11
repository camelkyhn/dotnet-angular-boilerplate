import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const SINGLE = "[data-testid='section-select-single']";
const MULTIPLE = "[data-testid='section-select-multiple']";
const FORM = "[data-testid='section-select-form']";
const LONG = "[data-testid='section-select-long']";
const SEARCH = "[data-testid='section-select-search']";
const SEARCH_MULTIPLE = "[data-testid='section-select-search-multiple']";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.abort());
	await page.goto("/Showcase");
	await expect(page.locator(SINGLE)).toBeVisible();
}

function trigger(page: Page, section: string) {
	return page.locator(`${section} .ui-select-trigger`).first();
}

function options(page: Page, section: string) {
	return page.locator(`${section} [role='option']`);
}

function option(page: Page, section: string, label: string) {
	return page.locator(`${section} [role='option']`, {hasText: label});
}

test.describe("select", () => {

	test("a single select shows the selected item and its options with icons, descriptions and html", async ({page}) => {
		await openShowcase(page);
		const button = trigger(page, SINGLE);

		await expect(button).toHaveAttribute("role", "combobox");
		await expect(button).toHaveAttribute("aria-haspopup", "listbox");
		await expect(button).toHaveAttribute("aria-expanded", "false");
		await expect(button).toHaveText("Wizard");
		await expect(button.locator(".ti-wand")).toBeVisible();
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);

		await button.click();
		await expect(button).toHaveAttribute("aria-expanded", "true");
		const listbox = page.locator(`${SINGLE} [role='listbox']`);
		await expect(listbox).toBeVisible();
		const id = await listbox.getAttribute("id");
		await expect(button).toHaveAttribute("aria-controls", id);
		await expect(options(page, SINGLE)).toHaveCount(6);
		await expect(option(page, SINGLE, "Fighter")).toContainText("Masters of martial combat");
		await expect(option(page, SINGLE, "Cleric").locator("b")).toHaveText("Cleric");
		await expect(option(page, SINGLE, "Cleric").locator("i").nth(1)).toHaveText("of the light");
		await expect(option(page, SINGLE, "Wizard")).toHaveAttribute("aria-selected", "true");
		await expect(option(page, SINGLE, "Wizard")).toHaveClass(/ui-select-option-selected/);
		await expect(option(page, SINGLE, "Wizard").locator(".ti-check")).not.toHaveClass(/invisible/);
		await expect(option(page, SINGLE, "Fighter").locator(".ti-check")).toHaveClass(/invisible/);
		await expect(option(page, SINGLE, "Bard")).toHaveAttribute("aria-disabled", "true");

		const rogueParts = await option(page, SINGLE, "Rogue").locator(":scope > *").evaluateAll(xs => xs.map(x => x.className));
		expect(rogueParts.findIndex(x => x.includes("ti-mask"))).toBeGreaterThan(rogueParts.findIndex(x => x.includes("flex-column")));
		const fighterParts = await option(page, SINGLE, "Fighter").locator(":scope > *").evaluateAll(xs => xs.map(x => x.className));
		expect(fighterParts.findIndex(x => x.includes("ti-sword"))).toBeLessThan(fighterParts.findIndex(x => x.includes("flex-column")));
	});

	test("clicking an option selects it, closes the list and keeps the focus on the select", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SINGLE).click();
		await option(page, SINGLE, "Fighter").click();

		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);
		await expect(page.getByTestId("select-single-output")).toHaveText("fighter");
		await expect(page.getByTestId("select-single-changes")).toHaveText("1");
		await expect(trigger(page, SINGLE)).toHaveText("Fighter");
		await expect(trigger(page, SINGLE)).toBeFocused();

		await trigger(page, SINGLE).click();
		await option(page, SINGLE, "Fighter").click();
		await expect(page.getByTestId("select-single-changes")).toHaveText("1");
	});

	test("a disabled option can not be selected", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SINGLE).click();
		await option(page, SINGLE, "Bard").click({force: true});

		await expect(page.getByTestId("select-single-output")).toHaveText("wizard");
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toBeVisible();
	});

	test("the hovered option is highlighted differently from the selected one", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SINGLE).click();
		await option(page, SINGLE, "Rogue").hover();

		await expect(option(page, SINGLE, "Rogue")).toHaveClass(/ui-select-option-active/);
		await expect(option(page, SINGLE, "Wizard")).not.toHaveClass(/ui-select-option-active/);
		const colors = await page.evaluate(() => {
			const color = (text: string) => getComputedStyle([...document.querySelectorAll("[data-testid='section-select-single'] [role='option']")].find(x => x.textContent.includes(text))).backgroundColor;
			return {hovered: color("Rogue"), selected: color("Wizard"), plain: color("Fighter")};
		});
		expect(new Set([colors.hovered, colors.selected, colors.plain]).size).toBe(3);
		const id = await option(page, SINGLE, "Rogue").getAttribute("id");
		await expect(trigger(page, SINGLE)).toHaveAttribute("aria-activedescendant", id);
	});

	test("the keyboard opens, moves, skips disabled options, selects and closes", async ({page}) => {
		await openShowcase(page);
		const button = trigger(page, SINGLE);
		await button.focus();

		await page.keyboard.press("ArrowDown");
		await expect(button).toHaveAttribute("aria-expanded", "true");
		await expect(option(page, SINGLE, "Wizard")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("ArrowDown");
		await page.keyboard.press("ArrowDown");
		await expect(option(page, SINGLE, "Cleric")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("ArrowDown");
		await expect(option(page, SINGLE, "Ranger")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("ArrowDown");
		await expect(option(page, SINGLE, "Ranger")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("Home");
		await expect(option(page, SINGLE, "Fighter")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("End");
		await expect(option(page, SINGLE, "Ranger")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("Enter");

		await expect(button).toHaveAttribute("aria-expanded", "false");
		await expect(page.getByTestId("select-single-output")).toHaveText("ranger");
		await expect(button).toBeFocused();

		await page.keyboard.press(" ");
		await expect(button).toHaveAttribute("aria-expanded", "true");
		await page.keyboard.press("ArrowUp");
		await page.keyboard.press("Escape");
		await expect(button).toHaveAttribute("aria-expanded", "false");
		await expect(page.getByTestId("select-single-output")).toHaveText("ranger");

		await page.keyboard.press("ArrowUp");
		await expect(button).toHaveAttribute("aria-expanded", "true");
		await page.keyboard.press("Tab");
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);
	});

	test("typing jumps to the matching option and repeated letters cycle", async ({page}) => {
		await openShowcase(page);
		await trigger(page, LONG).focus();

		await page.keyboard.press("c");
		await expect(option(page, LONG, "Cedar")).toHaveClass(/ui-select-option-active/);
		await page.waitForTimeout(600);
		await page.keyboard.press("a");
		await expect(option(page, LONG, "Alder")).toHaveClass(/ui-select-option-active/);
		await page.waitForTimeout(600);
		await page.keyboard.press("a");
		await expect(option(page, LONG, "Amber")).toHaveClass(/ui-select-option-active/);
		await page.waitForTimeout(600);
		await page.keyboard.type("wi");
		await expect(option(page, LONG, "Willow")).toHaveClass(/ui-select-option-active/);
		await expect(option(page, LONG, "Willow")).toBeInViewport();
		await page.keyboard.press("Enter");

		await expect(page.getByTestId("select-long-output")).toHaveText("willow");
	});

	test("a long list scrolls inside its menu", async ({page}) => {
		await openShowcase(page);
		await trigger(page, LONG).click();

		const menu = page.locator(`${LONG} [role='listbox']`);
		const size = await menu.evaluate(x => ({client: x.clientHeight, scroll: x.scrollHeight}));
		expect(size.scroll).toBeGreaterThan(size.client);
		await page.keyboard.press("End");
		await expect(option(page, LONG, "Zinnia")).toBeInViewport();
	});

	test("the menu opens upward when there is no room below", async ({page}) => {
		await page.setViewportSize({width: 1000, height: 500});
		await openShowcase(page);
		await page.waitForLoadState("networkidle");
		const scrollHeight = await page.evaluate(() => document.documentElement.scrollHeight);
		await expect.poll(() => page.evaluate(() => document.documentElement.scrollHeight), {intervals: [300]}).toBe(scrollHeight);
		await trigger(page, LONG).evaluate(x => window.scrollBy({top: x.getBoundingClientRect().bottom - window.innerHeight + 10, behavior: "instant"}));
		const box = await trigger(page, LONG).boundingBox();
		await page.mouse.click(box.x + box.width / 2, box.y + box.height / 2);

		const menu = page.locator(`${LONG} .ui-select-menu`);
		await expect(menu).toHaveClass(/ui-select-menu-up/);
		const menuBox = await menu.boundingBox();
		const triggerBox = await trigger(page, LONG).boundingBox();
		expect(menuBox.y + menuBox.height).toBeLessThanOrEqual(triggerBox.y);
	});

	test("a click outside or on the select again closes the list", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SINGLE).click();
		await page.locator("h5", {hasText: "29 - Single select"}).click();
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);

		await trigger(page, SINGLE).click();
		await trigger(page, SINGLE).click();
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);
		await expect(page.getByTestId("select-single-output")).toHaveText("wizard");
	});

	test("a multiple select toggles options without closing", async ({page}) => {
		await openShowcase(page);
		const button = trigger(page, MULTIPLE);
		await expect(button).toHaveText("Elvish");
		await button.click();

		const listbox = page.locator(`${MULTIPLE} [role='listbox']`);
		await expect(listbox).toHaveAttribute("aria-multiselectable", "true");
		await expect(option(page, MULTIPLE, "Elvish").locator(".ui-select-check")).toHaveClass(/ui-select-check-checked/);
		await option(page, MULTIPLE, "Dwarvish").click();
		await option(page, MULTIPLE, "Common").click();
		await option(page, MULTIPLE, "Draconic").click({force: true});

		await expect(listbox).toBeVisible();
		await expect(page.getByTestId("select-multiple-output")).toHaveText("1,2,3");
		await expect(button.locator(".ui-select-value")).toHaveText("Common, Elvish, Dwarvish");
		await expect(button.locator(".ui-select-count")).toHaveText("3");
		await expect(button).not.toHaveAttribute("title");
		await button.hover();
		await expect(page.locator(".tooltip.ui-tooltip")).toHaveText("Common, Elvish, Dwarvish");
		await page.mouse.move(0, 0);
		await expect(page.locator(".tooltip.ui-tooltip")).toHaveCount(0);
		await expect(option(page, MULTIPLE, "Common")).toHaveAttribute("aria-selected", "true");

		await option(page, MULTIPLE, "Elvish").click();
		await expect(page.getByTestId("select-multiple-output")).toHaveText("1,3");
		await page.keyboard.press("Escape");
		await expect(listbox).toHaveCount(0);
	});

	test("the keyboard toggles options of a multiple select", async ({page}) => {
		await openShowcase(page);
		await trigger(page, MULTIPLE).focus();
		await page.keyboard.press("Enter");
		await page.keyboard.press("Home");
		await page.keyboard.press(" ");
		await page.keyboard.press("ArrowDown");
		await page.keyboard.press("Enter");

		await expect(page.locator(`${MULTIPLE} [role='listbox']`)).toBeVisible();
		await expect(page.getByTestId("select-multiple-output")).toHaveText("1");
		await expect(trigger(page, MULTIPLE).locator(".ui-select-value")).toHaveText("Common");
	});

	test("an emptied multiple select shows its placeholder", async ({page}) => {
		await openShowcase(page);
		await trigger(page, MULTIPLE).click();
		await option(page, MULTIPLE, "Elvish").click();

		await expect(trigger(page, MULTIPLE).locator(".ui-select-placeholder")).toHaveText("Pick the languages");
		await expect(page.getByTestId("select-multiple-output")).toHaveText("");
	});

	test("required selects block the form until they have a value", async ({page}) => {
		await openShowcase(page);
		const submit = page.getByTestId("select-form-submit");
		const classSelect = page.locator(`${FORM} app-select`).first();
		await expect(submit).toBeDisabled();
		await expect(trigger(page, FORM)).toHaveAttribute("aria-required", "true");
		await expect(trigger(page, FORM).locator(".ui-select-placeholder")).toHaveText("Select...");

		await trigger(page, FORM).focus();
		await page.keyboard.press("Tab");
		await expect(classSelect).toHaveClass(/is-invalid/);
		await expect(page.locator(FORM)).toContainText("This field is required.");
		const invalidBorderColor = await page.evaluate(() => {
			const probe = document.createElement("div");
			probe.style.color = "var(--bs-form-invalid-border-color)";
			document.body.appendChild(probe);
			const color = getComputedStyle(probe).color;
			probe.remove();
			return color;
		});
		await expect(trigger(page, FORM)).toHaveCSS("border-top-color", invalidBorderColor);

		await trigger(page, FORM).click();
		await option(page, FORM, "Cleric").click();
		await expect(classSelect).not.toHaveClass(/is-invalid/);
		await expect(submit).toBeDisabled();
		await page.locator(`${FORM} .ui-select-trigger`).nth(1).click();
		await option(page, FORM, "Infernal").click();
		await page.keyboard.press("Escape");

		await expect(submit).toBeEnabled();
		await submit.click();
		await expect(page.getByTestId("select-form-output")).toHaveText("cleric / 5");
	});

	test("a disabled select can not be opened", async ({page}) => {
		await openShowcase(page);
		const button = trigger(page, "[data-testid='section-select-disabled']");

		await expect(button).toBeDisabled();
		await expect(button).toHaveText("Rogue");
		await button.click({force: true});
		await expect(page.locator("[data-testid='section-select-disabled'] [role='listbox']")).toHaveCount(0);
	});

	test("object values are matched by compareWith and both sizes stay in sync", async ({page}) => {
		await openShowcase(page);
		const small = page.locator("[data-testid='section-select-sizes'] .ui-select-trigger").first();
		const large = page.locator("[data-testid='section-select-sizes'] .ui-select-trigger").nth(1);
		await expect(small).toHaveText("Shield");
		await expect(large).toHaveText("Shield");
		await expect(small).toHaveClass(/form-select-sm/);
		await expect(large).toHaveClass(/form-select-lg/);
		const largeBox = await large.boundingBox();
		const smallBox = await small.boundingBox();
		expect(largeBox.height).toBeGreaterThan(smallBox.height);

		await small.click();
		await page.locator("[data-testid='section-select-sizes'] [role='option']", {hasText: "Bow"}).click();
		await expect(large).toHaveText("Bow");
		await expect(page.getByTestId("select-object-output")).toHaveText("Bow");
	});

	test("a select without options shows the empty text", async ({page}) => {
		await openShowcase(page);
		await trigger(page, "[data-testid='section-select-empty']").click();

		await expect(page.locator("[data-testid='section-select-empty'] [role='listbox']")).toContainText("No records found");
		await expect(page.locator("[data-testid='section-select-empty'] [role='option']")).toHaveCount(0);
	});

	test("the label focuses the select", async ({page}) => {
		await openShowcase(page);
		await page.locator("label[for='selectSingle']").click();

		await expect(trigger(page, SINGLE)).toBeFocused();
	});

	test("the placeholder is translated", async ({page}) => {
		await page.addInitScript(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await openShowcase(page);

		await expect(trigger(page, FORM).locator(".ui-select-placeholder")).toHaveText("Seçiniz...");
	});

	test("the search field filters the options and takes the keyboard", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SEARCH).click();
		const search = page.locator(`${SEARCH} input[type='search']`);

		await expect(search).toBeFocused();
		await expect(search).toHaveAttribute("placeholder", "Search");
		await expect(search).toHaveAttribute("role", "combobox");
		const id = await page.locator(`${SEARCH} [role='listbox']`).getAttribute("id");
		await expect(search).toHaveAttribute("aria-controls", id);
		await expect(option(page, SEARCH, "Oak")).toHaveClass(/ui-select-option-active/);
		await expect(trigger(page, SEARCH)).not.toHaveAttribute("aria-activedescendant");

		await search.fill("ER");
		await expect(options(page, SEARCH)).toHaveText(["Alder", "Amber", "Fern", "Juniper", "Umber"]);
		await expect(option(page, SEARCH, "Alder")).toHaveClass(/ui-select-option-active/);
		const alderId = await option(page, SEARCH, "Alder").getAttribute("id");
		await expect(search).toHaveAttribute("aria-activedescendant", alderId);
		await page.keyboard.press("ArrowDown");
		await page.keyboard.press("ArrowDown");
		await expect(option(page, SEARCH, "Fern")).toHaveClass(/ui-select-option-active/);
		await page.keyboard.press("Enter");

		await expect(page.locator(`${SEARCH} [role='listbox']`)).toHaveCount(0);
		await expect(page.getByTestId("select-search-output")).toHaveText("fern");
		await expect(trigger(page, SEARCH)).toBeFocused();
	});

	test("the search field keeps spaces and letters, and shows the empty text without a match", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SEARCH).click();
		const search = page.locator(`${SEARCH} input[type='search']`);

		await page.keyboard.type("o k");
		await expect(search).toHaveValue("o k");
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toContainText("No records found");
		await expect(page.getByTestId("select-search-output")).toHaveText("oak");
		await page.keyboard.press("Enter");
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toBeVisible();

		await page.keyboard.press("Escape");
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toHaveCount(0);
		await expect(trigger(page, SEARCH)).toBeFocused();
		await trigger(page, SEARCH).click();
		await expect(search).toHaveValue("");
		await expect(options(page, SEARCH)).toHaveCount(27);
	});

	test("escape and the arrow keys inside the open list raise no page errors", async ({page}) => {
		const errors: string[] = [];
		page.on("pageerror", error => errors.push(error.message));
		await openShowcase(page);

		for (const section of [SEARCH, SEARCH_MULTIPLE]) {
			await trigger(page, section).click();
			await expect(page.locator(`${section} input[type='search']`)).toBeFocused();
			await page.keyboard.press("ArrowDown");
			await page.keyboard.press("ArrowUp");
			await page.keyboard.press("Escape");
			await expect(page.locator(`${section} [role='listbox']`)).toHaveCount(0);
		}

		await trigger(page, SINGLE).click();
		await page.locator(`${SINGLE} [role='listbox']`).focus();
		await page.keyboard.press("ArrowDown");
		await page.keyboard.press("ArrowUp");
		await page.keyboard.press("Escape");
		expect(errors).toEqual([]);
	});

	test("clicking inside the search field keeps the list open and clicking outside closes it", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SEARCH).click();
		await page.locator(`${SEARCH} input[type='search']`).click();
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toBeVisible();

		await page.locator("h5", {hasText: "36 - Searchable"}).click();
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toHaveCount(0);

		await trigger(page, SEARCH).click();
		await page.keyboard.press("Tab");
		await expect(page.locator(`${SEARCH} [role='listbox']`)).toHaveCount(0);
	});

	test("the clear button empties a single select and gives the focus back", async ({page}) => {
		await openShowcase(page);
		const clear = page.locator(`${SEARCH} .ui-select-clear`);
		await expect(clear).toHaveAttribute("aria-label", "Clear");
		await expect(trigger(page, SEARCH)).toHaveClass(/ui-select-trigger-clearable/);

		await clear.click();
		await expect(page.getByTestId("select-search-output")).toHaveText("null");
		await expect(trigger(page, SEARCH).locator(".ui-select-placeholder")).toBeVisible();
		await expect(clear).toHaveCount(0);
		await expect(trigger(page, SEARCH)).toBeFocused();
		await expect(trigger(page, SEARCH)).not.toHaveClass(/ui-select-trigger-clearable/);
	});

	test("backspace on a clearable select clears it and the clear button is a tab stop", async ({page}) => {
		await openShowcase(page);
		await trigger(page, SEARCH).focus();
		await page.keyboard.press("Tab");
		await expect(page.locator(`${SEARCH} .ui-select-clear`)).toBeFocused();

		await trigger(page, SEARCH).focus();
		await page.keyboard.press("Backspace");
		await expect(page.getByTestId("select-search-output")).toHaveText("null");
		await page.keyboard.press("Backspace");
		await expect(page.getByTestId("select-search-output")).toHaveText("null");
	});

	test("a searchable multiple select keeps the search while toggling and clears every value", async ({page}) => {
		await openShowcase(page);
		const button = trigger(page, SEARCH_MULTIPLE);
		await expect(button.locator(".ui-select-value")).toHaveText("Fighter, Ranger");
		await button.click();
		const search = page.locator(`${SEARCH_MULTIPLE} input[type='search']`);
		await expect(search).toHaveAttribute("placeholder", "Find a class");

		await search.fill("arcane");
		await expect(options(page, SEARCH_MULTIPLE)).toHaveText([/Wizard/]);
		await option(page, SEARCH_MULTIPLE, "Wizard").click();
		await expect(search).toHaveValue("arcane");
		await expect(search).toBeFocused();
		await expect(page.getByTestId("select-search-multiple-output")).toHaveText("fighter,wizard,ranger");

		await page.keyboard.press("Escape");
		await page.locator(`${SEARCH_MULTIPLE} .ui-select-clear`).click();
		await expect(page.getByTestId("select-search-multiple-output")).toHaveText("");
		await expect(button.locator(".ui-select-placeholder")).toBeVisible();
	});

	test("clearing a required select makes the form invalid again", async ({page}) => {
		await openShowcase(page);
		await trigger(page, FORM).click();
		await option(page, FORM, "Cleric").click();
		await expect(page.locator(`${FORM} .ui-select-clear`)).toBeVisible();

		await page.locator(`${FORM} .ui-select-clear`).click();
		await expect(page.locator(`${FORM} app-select`).first()).toHaveClass(/is-invalid/);
		await expect(page.locator(FORM)).toContainText("This field is required.");
	});

	test("a disabled select has no clear button", async ({page}) => {
		await openShowcase(page);

		await expect(page.locator("[data-testid='section-select-disabled'] .ui-select-clear")).toHaveCount(0);
	});

	test("a tap selects an option on a phone", async ({browser, baseURL}) => {
		const context = await browser.newContext({viewport: {width: 375, height: 740}, isMobile: true, hasTouch: true, baseURL, ignoreHTTPSErrors: true});
		const page = await context.newPage();
		await openShowcase(page);
		await trigger(page, SINGLE).tap();
		await option(page, SINGLE, "Ranger").tap();

		await expect(page.getByTestId("select-single-output")).toHaveText("ranger");
		await expect(page.locator(`${SINGLE} [role='listbox']`)).toHaveCount(0);
		await context.close();
	});

	test("screenshots", async ({page}) => {
		for (const colorScheme of ["light", "dark"] as const) {
			await page.emulateMedia({colorScheme});
			await page.setViewportSize({width: 900, height: 900});
			await openShowcase(page);
			await page.locator(SINGLE).scrollIntoViewIfNeeded();
			await trigger(page, SINGLE).click();
			await option(page, SINGLE, "Rogue").hover();
			await page.waitForTimeout(400);
			await page.locator(SINGLE).screenshot({path: `e2e/screenshots/select-single-${colorScheme}.png`, style: ".ui-select-menu{position:static!important}"});
			await page.keyboard.press("Escape");

			await trigger(page, MULTIPLE).click();
			await option(page, MULTIPLE, "Common").click();
			await page.waitForTimeout(400);
			await page.locator(MULTIPLE).screenshot({path: `e2e/screenshots/select-multiple-${colorScheme}.png`, style: ".ui-select-menu{position:static!important}"});
		}
	});
});