import {test, expect, Locator, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const SHOWCASE_URL = "/Showcase";
const ROW = ".list-item-row";
const TOGGLE = ".list-item-toggle";
const SELECTED_ROW = ".list-item-row-selected";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto(SHOWCASE_URL);
	await expect(page.getByTestId("section-list-plain").locator(ROW).first()).toBeVisible();
}

function row(section: Locator, label: string): Locator {
	return section.locator(ROW, {hasText: label});
}

async function expand(section: Locator, ...labels: string[]): Promise<void> {
	for (const label of labels) {
		await row(section, label).locator(TOGGLE).click();
		await section.evaluate(async element => {
			await new Promise(resolve => requestAnimationFrame(() => requestAnimationFrame(resolve)));
			await Promise.all(element.getAnimations({subtree: true}).map(animation => animation.finished));
		});
	}
}

test.describe("list", () => {

	test("a plain list renders only the root items, without any control", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-plain");

		await expect(section.locator(ROW)).toHaveCount(4);
		await expect(section.locator(TOGGLE)).toHaveCount(0);
		await expect(section.locator("input")).toHaveCount(0);
		await expect(row(section, "Races").locator("i.ti-folder")).toBeVisible();
		await expect(section.locator("ul")).toHaveAttribute("aria-label", "Plain list");

		await section.screenshot({path: "e2e/screenshots/list-plain.png"});
	});

	test("an empty list shows the empty state", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-empty");

		await expect(section.locator(ROW)).toHaveCount(0);
		await expect(section.locator(".list-empty")).toContainText("No records found");

		await section.screenshot({path: "e2e/screenshots/list-empty.png"});
	});

	test("a tree starts collapsed and expands level by level", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-tree");

		await expect(section.locator(ROW)).toHaveCount(3);
		await expect(section.locator(TOGGLE)).toHaveCount(2);
		await expect(row(section, "Races").locator(TOGGLE)).toHaveAttribute("aria-expanded", "false");

		await expand(section, "Races");
		await expect(section.locator(ROW)).toHaveCount(5);
		await expect(row(section, "Races").locator(TOGGLE)).toHaveAttribute("aria-expanded", "true");

		await expand(section, "Elves");
		await expect(section.locator(ROW)).toHaveCount(7);
		await expect(row(section, "High Elf")).toBeVisible();

		await section.screenshot({path: "e2e/screenshots/list-tree.png"});

		await expand(section, "Races");
		await expect(section.locator(ROW)).toHaveCount(3);
	});

	test("the levels of a tree are indented", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-expanded");
		const paddingOf = (label: string): Promise<number> => row(section, label).evaluate(x => parseFloat(getComputedStyle(x).paddingInlineStart));

		const root = await paddingOf("Races");
		const child = await paddingOf("Elves");
		const grandchild = await paddingOf("High Elf");

		expect(child).toBeGreaterThan(root);
		expect(grandchild - child).toBeCloseTo(child - root);
	});

	test("the row of a parent which can not be selected toggles it", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-tree");

		await row(section, "Classes").locator(".list-item-content").click();
		await expect(row(section, "Fighter")).toBeVisible();

		await row(section, "Classes").locator(".list-item-content").click();
		await expect(row(section, "Fighter")).toHaveCount(0);
	});

	test("the toggle works with the keyboard and is named after its item", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-tree");
		const toggle = section.getByRole("button", {name: "Classes"});

		await toggle.focus();
		await page.keyboard.press("Enter");
		await expect(row(section, "Fighter")).toBeVisible();

		await page.keyboard.press("Space");
		await expect(row(section, "Fighter")).toHaveCount(0);
	});

	test("isExpandedByDefault starts open and can still be collapsed", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-expanded");

		await expect(section.locator(ROW)).toHaveCount(9);

		await expand(section, "Classes");
		await expect(section.locator(ROW)).toHaveCount(7);

		await expand(section, "Classes");
		await expect(section.locator(ROW)).toHaveCount(9);
	});

	test("a tree which can not be collapsed has no toggles", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-fixed");

		await expect(section.locator(ROW)).toHaveCount(9);
		await expect(section.locator(TOGGLE)).toHaveCount(0);

		await row(section, "Races").locator(".list-item-content").click();
		await expect(section.locator(ROW)).toHaveCount(9);

		await section.screenshot({path: "e2e/screenshots/list-not-collapsible.png"});
	});

	test("single selection keeps one leaf selected and parents have no control", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-single");
		const output = page.getByTestId("list-single-output");

		await expand(section, "Races", "Classes");
		await expect(section.locator("input[type='radio']")).toHaveCount(4);
		await expect(section.locator("input[type='checkbox']")).toHaveCount(0);
		await expect(row(section, "Races").locator("input")).toHaveCount(0);
		await expect(row(section, "Backgrounds").locator("input")).toHaveCount(1);

		await row(section, "Dwarf").locator("label").click();
		await expect(output).toHaveText("Dwarf");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(1);

		await row(section, "Fighter").locator("label").click();
		await expect(output).toHaveText("Fighter");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(1);
		await expect(row(section, "Dwarf").locator("input")).not.toBeChecked();

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-single-selection.png"});
	});

	test("a selection is kept while its parent is collapsed", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-single");

		await expand(section, "Classes");
		await row(section, "Wizard").locator("label").click();
		await expand(section, "Classes");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(0);

		await expand(section, "Classes");
		await expect(row(section, "Wizard").locator("input")).toBeChecked();
		await expect(page.getByTestId("list-single-output")).toHaveText("Wizard");
	});

	test("multiple selection adds and removes leaves in tree order", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-multiple");
		const output = page.getByTestId("list-multiple-output");

		await expand(section, "Races", "Classes");
		await expect(section.locator("input[type='checkbox']")).toHaveCount(4);
		await expect(section.locator("input[type='radio']")).toHaveCount(0);
		await expect(row(section, "Classes").locator("input")).toHaveCount(0);

		await row(section, "Wizard").locator("label").click();
		await row(section, "Dwarf").locator("label").click();
		await expect(output).toHaveText("Dwarf, Wizard");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(2);

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-multiple-selection.png"});

		await row(section, "Wizard").locator("label").click();
		await expect(output).toHaveText("Dwarf");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(1);
	});

	test("clearSelection removes the whole selection", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-multiple");

		await expand(section, "Classes");
		await row(section, "Fighter").locator("label").click();
		await row(section, "Backgrounds").locator("label").click();

		await page.getByTestId("list-multiple-clear").click();

		await expect(page.getByTestId("list-multiple-output")).toHaveText("");
		await expect(section.locator("input:checked")).toHaveCount(0);
		await expect(section.locator(SELECTED_ROW)).toHaveCount(0);
	});

	test("reloaded items keep the expanded and selected ones by tracking key", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-multiple");

		await expand(section, "Classes");
		await row(section, "Wizard").locator("label").click();
		await row(section, "Backgrounds").locator("label").click();

		await page.getByTestId("list-multiple-reload").click();

		await expect(row(section, "Classes").locator(TOGGLE)).toHaveAttribute("aria-expanded", "true");
		await expect(row(section, "Backgrounds").locator("input")).toBeChecked();
		await expect(row(section, "Wizard").locator("input")).toBeChecked();
		await expect(section.locator(SELECTED_ROW)).toHaveCount(2);
		await expect(row(section, "Dwarf")).toHaveCount(0);
	});

	test("a selectable parent is selected instead of toggled by its row", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-single-parent");
		const output = page.getByTestId("list-single-parent-output");

		await expect(section.locator("input[type='radio']")).toHaveCount(3);

		await row(section, "Races").locator("label").click();
		await expect(output).toHaveText("Races");
		await expect(section.locator(ROW)).toHaveCount(3);

		await expand(section, "Races");
		await expect(output).toHaveText("Races");
		await expect(section.locator(ROW)).toHaveCount(5);

		await row(section, "Dwarf").locator("label").click();
		await expect(output).toHaveText("Dwarf");
		await expect(row(section, "Races").locator("input")).not.toBeChecked();
	});

	test("a selected parent does not select its children", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-multiple-parent");
		const output = page.getByTestId("list-multiple-parent-output");

		await expand(section, "Classes");
		await row(section, "Classes").locator("label").click();
		await expect(output).toHaveText("Classes");
		await expect(row(section, "Fighter").locator("input")).not.toBeChecked();

		await row(section, "Fighter").locator("label").click();
		await expect(output).toHaveText("Classes, Fighter");

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-selectable-parents.png"});
	});

	test("every list has its own radio group", async ({page}) => {
		await openShowcase(page);
		const single = page.getByTestId("section-list-single");
		const plainSingle = page.getByTestId("section-list-plain-single");

		await row(single, "Backgrounds").locator("label").click();
		await row(plainSingle, "Backgrounds").locator("label").click();

		await expect(row(single, "Backgrounds").locator("input")).toBeChecked();
		await expect(row(plainSingle, "Backgrounds").locator("input")).toBeChecked();
	});

	test("an item with children is a normal selectable item on a plain list", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-plain-single");

		await expect(section.locator("input[type='radio']")).toHaveCount(3);

		await row(section, "Races").locator("label").click();
		await expect(page.getByTestId("list-plain-single-output")).toHaveText("Races");
	});

	test("the radios work with the keyboard", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-plain-single");

		await row(section, "Races").locator("input").focus();
		await page.keyboard.press("Space");
		await page.keyboard.press("ArrowDown");

		await expect(row(section, "Classes").locator("input")).toBeChecked();
		await expect(page.getByTestId("list-plain-single-output")).toHaveText("Classes");
	});

	test("preset items start expanded, and single selection keeps only the first selectable one", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-preset");

		await expect(row(section, "Dwarf")).toBeVisible();
		await expect(row(section, "Races").locator(TOGGLE)).toHaveAttribute("aria-expanded", "true");
		await expect(section.locator(SELECTED_ROW)).toHaveCount(1);
		await expect(row(section, "Dwarf").locator("input")).toBeChecked();
		await expect(row(section, "Backgrounds").locator("input")).not.toBeChecked();
	});

	test("a custom item template replaces the label and receives the data", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-template");

		await expect(page.getByTestId("list-template-3")).toHaveText("3");
		await expect(row(section, "High Elf").locator(".badge")).toBeVisible();
		await expect(section.locator("i.ti-folder")).toHaveCount(0);

		await section.screenshot({path: "e2e/screenshots/list-template.png"});
	});

	test("a long label wraps on a small screen", async ({page}) => {
		await page.setViewportSize({width: 375, height: 800});
		await openShowcase(page);
		const section = page.getByTestId("section-list-plain");
		const longRow = row(section, "A long item label");

		const hasOverflow = await page.evaluate(() => document.documentElement.scrollWidth > document.documentElement.clientWidth);
		expect(hasOverflow).toBe(false);
		const longRowBox = await longRow.boundingBox();
		const racesRowBox = await row(section, "Races").boundingBox();
		expect(longRowBox.height).toBeGreaterThan(racesRowBox.height);

		await section.screenshot({path: "e2e/screenshots/list-small-screen.png"});
	});

	test("using the lists leaves no warnings or errors in the console", async ({page}) => {
		await openShowcase(page);
		const messages: string[] = [];
		page.on("console", message => {
			if (["warning", "error"].includes(message.type())) {
				messages.push(message.text());
			}
		});
		page.on("pageerror", error => messages.push(error.message));
		const section = page.getByTestId("section-list-multiple-parent");

		await expand(section, "Races", "Elves");
		await row(section, "High Elf").locator("label").click();
		await row(section, "Races").locator("label").click();
		await expand(section, "Races");
		await page.getByTestId("list-multiple-reload").click();
		await page.getByTestId("list-multiple-clear").click();

		expect(messages).toEqual([]);
	});
});

test.describe("list selection links", () => {

	test("isChildrenSelectedWithParent selects all the children of a parent, also the collapsed ones", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-children-linked");

		await row(section, "Races").locator("label").click();

		await expect(page.getByTestId("list-children-linked-output")).toHaveText("Races, Elves, High Elf, Wood Elf, Dwarf");
		await expect(row(section, "Races").locator(TOGGLE)).toHaveAttribute("aria-expanded", "false");

		await expand(section, "Races", "Elves");
		await expect(section.locator(ROW)).toHaveCount(7);
		await expect(section.locator("input:checked")).toHaveCount(5);
		await expect(section.locator(SELECTED_ROW)).toHaveCount(5);

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-children-linked.png"});
	});

	test("isChildrenSelectedWithParent unselects all the children of a parent", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-children-linked");

		await expand(section, "Races", "Elves");
		await row(section, "Races").locator("label").click();
		await row(section, "Elves").locator("label").click();

		await expect(page.getByTestId("list-children-linked-output")).toHaveText("Races, Dwarf");
		await expect(section.locator("input:checked")).toHaveCount(2);
		await expect(row(section, "High Elf").locator("input")).not.toBeChecked();
		await expect(row(section, "Wood Elf").locator("input")).not.toBeChecked();
	});

	test("isChildrenSelectedWithParent does not touch the parents of a child", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-children-linked");
		const output = page.getByTestId("list-children-linked-output");

		await expand(section, "Classes");
		await row(section, "Fighter").locator("label").click();
		await expect(output).toHaveText("Fighter");
		await expect(row(section, "Classes").locator("input")).not.toBeChecked();

		await row(section, "Classes").locator("label").click();
		await expect(output).toHaveText("Classes, Fighter, Wizard");

		await row(section, "Wizard").locator("label").click();
		await expect(output).toHaveText("Classes, Fighter");
		await expect(row(section, "Classes").locator("input")).toBeChecked();
	});

	test("isChildrenSelectedWithParent keeps a partial selection after a reload", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-children-linked");
		const output = page.getByTestId("list-children-linked-output");

		await expand(section, "Classes");
		await row(section, "Classes").locator("label").click();
		await row(section, "Fighter").locator("label").click();
		await expect(output).toHaveText("Classes, Wizard");

		await page.getByTestId("list-children-linked-reload").click();

		await expect(row(section, "Classes").locator(TOGGLE)).toHaveAttribute("aria-expanded", "true");
		await expect(row(section, "Classes").locator("input")).toBeChecked();
		await expect(row(section, "Wizard").locator("input")).toBeChecked();
		await expect(row(section, "Fighter").locator("input")).not.toBeChecked();

		await row(section, "Backgrounds").locator("label").click();
		await expect(output).toHaveText("Classes, Wizard, Backgrounds");
	});

	test("isParentRequiredByChild selects all the parents of a child", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-parent-required");

		await expand(section, "Races", "Elves");
		await row(section, "High Elf").locator("label").click();

		await expect(page.getByTestId("list-parent-required-output")).toHaveText("Races, Elves, High Elf");
		await expect(row(section, "Wood Elf").locator("input")).not.toBeChecked();
		await expect(row(section, "Dwarf").locator("input")).not.toBeChecked();

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-parent-required.png"});
	});

	test("isParentRequiredByChild selects the parents of a parent, but not its children", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-parent-required");

		await expand(section, "Races", "Elves");
		await row(section, "Elves").locator("label").click();

		await expect(page.getByTestId("list-parent-required-output")).toHaveText("Races, Elves");
		await expect(row(section, "High Elf").locator("input")).not.toBeChecked();
	});

	test("isParentRequiredByChild keeps the parents of an unselected child", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-parent-required");
		const output = page.getByTestId("list-parent-required-output");

		await expand(section, "Races", "Elves");
		await row(section, "High Elf").locator("label").click();
		await expect(output).toHaveText("Races, Elves, High Elf");

		await row(section, "High Elf").locator("label").click();
		await expect(output).toHaveText("Races, Elves");
	});

	test("isParentRequiredByChild unselects the selected children of an unselected parent", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-parent-required");
		const output = page.getByTestId("list-parent-required-output");

		await expand(section, "Races", "Elves");
		await row(section, "High Elf").locator("label").click();
		await row(section, "Dwarf").locator("label").click();
		await expect(output).toHaveText("Races, Elves, High Elf, Dwarf");

		await row(section, "Elves").locator("label").click();
		await expect(output).toHaveText("Races, Dwarf");
		await expect(row(section, "High Elf").locator("input")).not.toBeChecked();

		await row(section, "Races").locator("label").click();
		await expect(output).toHaveText("");
		await expect(section.locator("input:checked")).toHaveCount(0);
	});

	test("isParentRequiredByChild unselects the children of a collapsed parent", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-parent-required");

		await expand(section, "Races", "Elves");
		await row(section, "High Elf").locator("label").click();
		await expand(section, "Elves");
		await expect(row(section, "High Elf")).toHaveCount(0);

		await row(section, "Elves").locator("label").click();
		await expect(page.getByTestId("list-parent-required-output")).toHaveText("Races");

		await expand(section, "Elves");
		await expect(row(section, "High Elf").locator("input")).not.toBeChecked();
	});

	test("both links select the children and the parents, with one event per click", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-both-links");
		const output = page.getByTestId("list-both-links-output");

		await expand(section, "Races", "Elves");

		await row(section, "Elves").locator("label").click();
		await expect(output).toHaveText("Races, Elves, High Elf, Wood Elf");
		await expect(page.getByTestId("list-both-links-events")).toHaveText("1");

		await page.mouse.move(0, 0);
		await section.screenshot({path: "e2e/screenshots/list-both-links.png"});

		await row(section, "Wood Elf").locator("label").click();
		await expect(output).toHaveText("Races, Elves, High Elf");
		await expect(page.getByTestId("list-both-links-events")).toHaveText("2");

		await row(section, "Races").locator("label").click();
		await expect(output).toHaveText("");
		await expect(page.getByTestId("list-both-links-events")).toHaveText("3");
		await expect(section.locator("input:checked")).toHaveCount(0);
	});

	test("preset items get their required parents, but the children of a parent stay as they are", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-preset-links");

		await expect(row(section, "High Elf").locator("input")).toBeChecked();
		await expect(row(section, "Elves").locator("input")).toBeChecked();
		await expect(row(section, "Races").locator("input")).toBeChecked();
		await expect(row(section, "Classes").locator("input")).toBeChecked();
		await expect(row(section, "Fighter").locator("input")).not.toBeChecked();
		await expect(row(section, "Wizard").locator("input")).not.toBeChecked();
		await expect(section.locator("input:checked")).toHaveCount(4);

		await section.screenshot({path: "e2e/screenshots/list-preset-links.png"});
	});

	test("single selection ignores both links", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-single-links");
		const output = page.getByTestId("list-single-links-output");

		await expand(section, "Races");

		await row(section, "Dwarf").locator("label").click();
		await expect(output).toHaveText("Dwarf");

		await row(section, "Races").locator("label").click();
		await expect(output).toHaveText("Races");
		await expect(section.locator("input:checked")).toHaveCount(1);
	});

	test("a tree without selectable parents ignores both links", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-leaf-links");

		await expand(section, "Classes");
		await row(section, "Fighter").locator("label").click();

		await expect(page.getByTestId("list-leaf-links-output")).toHaveText("Fighter");
		await expect(page.getByTestId("list-leaf-links-flags")).toHaveText("Fighter");
		await expect(section.locator("input:checked")).toHaveCount(1);
		await expect(row(section, "Classes").locator("input")).toHaveCount(0);
	});

	test("a plain list ignores both links", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-list-plain-links");

		await row(section, "Races").locator("label").click();

		await expect(page.getByTestId("list-plain-links-output")).toHaveText("Races");
		await expect(page.getByTestId("list-plain-links-flags")).toHaveText("Races");
		await expect(section.locator("input:checked")).toHaveCount(1);
		await expect(section.locator(ROW)).toHaveCount(3);
	});

	test("using the links leaves no warnings or errors in the console", async ({page}) => {
		await openShowcase(page);
		const messages: string[] = [];
		page.on("console", message => {
			if (["warning", "error"].includes(message.type())) {
				messages.push(message.text());
			}
		});
		page.on("pageerror", error => messages.push(error.message));
		const section = page.getByTestId("section-list-both-links");

		await expand(section, "Races", "Elves");
		await row(section, "Elves").locator("label").click();
		await row(section, "High Elf").locator("label").click();
		await expand(section, "Elves");
		await row(section, "Races").locator("label").click();
		await page.getByTestId("list-children-linked-reload").click();
		await expect(page.getByTestId("list-both-links-output")).toHaveText("");

		expect(messages).toEqual([]);
	});
});
