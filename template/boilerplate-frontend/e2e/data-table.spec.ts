import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const SHOWCASE_URL = "/Showcase";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto(SHOWCASE_URL);
	await expect(page.getByTestId("section-all-types").locator("table")).toBeVisible();
}

test.describe("data-table", () => {

	test("renders every column type", async ({page}) => {
		await openShowcase(page);
		const table = page.getByTestId("section-all-types").locator("table");
		const firstRow = table.locator("tbody tr").first();

		await expect(table.locator("thead th")).toHaveCount(13);
		await expect(firstRow.locator("td")).toHaveCount(13);
		await expect(firstRow.locator("td").nth(1)).toContainText("3.14");
		await expect(firstRow.locator("td").nth(2).locator("i.ti-currency-lira")).toBeVisible();
		await expect(firstRow.locator("td").nth(3).locator(".progress-bar")).toBeVisible();
		await expect(firstRow.locator("td").nth(4).locator("i.ti-check")).toBeVisible();
		await expect(firstRow.locator("td").nth(5).locator("span.badge")).toContainText("Active");
		await expect(firstRow.locator("td").nth(6).locator("a")).toBeVisible();
		const stars = firstRow.locator("td").nth(8).locator("i.ti-star");
		await expect(stars).toHaveCount(5);
		await expect(stars.and(page.locator(".text-warning"))).toHaveCount(1);
		const content = await stars.first().evaluate(icon => getComputedStyle(icon, "::before").content);
		expect(content).not.toBe("none");
		await expect(firstRow.locator("td").nth(9)).toContainText("2026-01-01");

		await page.getByTestId("section-all-types").screenshot({path: "e2e/screenshots/01-all-column-types.png"});
	});

	test("avatar falls back to an icon when the image url is missing", async ({page}) => {
		await openShowcase(page);
		const rows = page.getByTestId("section-all-types").locator("tbody tr");

		await expect(rows.nth(0).locator("td").nth(7).locator("img")).toBeVisible();
		await expect(rows.nth(1).locator("td").nth(7).locator(".app-avatar-fallback i.ti-user")).toBeVisible();
		await rows.nth(1).locator("td").nth(7).screenshot({path: "e2e/screenshots/08-avatar-fallback.png"});
	});

	test("hidden headers, columns and rows are not rendered", async ({page}) => {
		await openShowcase(page);
		const table = page.getByTestId("section-hidden").locator("table");

		await expect(table.locator("thead th")).toHaveCount(11);
		await expect(table.locator("thead")).not.toContainText("Number");
		await expect(table.locator("thead")).not.toContainText("Progress");
		await expect(table.locator("tbody tr")).toHaveCount(2);
		await expect(table.locator("tbody tr").first().locator("td")).toHaveCount(11);

		await page.getByTestId("section-hidden").screenshot({path: "e2e/screenshots/06-hidden.png"});
	});

	test("loading state shows skeleton rows and locks the controls", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-loading");

		await expect(section.locator("table")).toHaveAttribute("aria-busy", "true");
		await expect(section.locator(".data-table-tbody-loading-row")).toHaveCount(3);
		await expect(section.locator(".placeholder")).toHaveCount(39);
		await expect(section.locator("thead th button").first()).toBeDisabled();
		await expect(section.locator(".data-table-tbody-empty-row")).toHaveCount(0);

		await section.screenshot({path: "e2e/screenshots/03-loading.png"});
	});

	test("empty state is shown with the configured text", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-empty");

		await expect(section.locator(".data-table-tbody-empty-row")).toHaveCount(1);
		await expect(section.locator(".data-table-tbody-empty")).toContainText("No records found");
		await expect(section.locator(".data-table-tbody-empty")).toHaveAttribute("colspan", "13");

		await section.screenshot({path: "e2e/screenshots/04-empty.png"});
	});

	test("local pagination slices rows and reports the range", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-local");

		await expect(section.locator("tbody tr")).toHaveCount(10);
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("1-10 / 23");

		await section.getByRole("button", {name: "Page 2"}).click();
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("11-20 / 23");
		await expect(section.locator("tbody tr")).toHaveCount(10);

		await section.getByRole("button", {name: "Last page"}).click();
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("21-23 / 23");
		await expect(section.locator("tbody tr")).toHaveCount(3);

		await section.getByRole("button", {name: "First page"}).click();
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("1-10 / 23");
	});

	test("page size change resets to the first page", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-local");

		await section.getByRole("button", {name: "Page 2"}).click();
		await section.getByRole("combobox").selectOption("3");
		await expect(section.locator("tbody tr")).toHaveCount(3);
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("1-3 / 23");
	});

	test("local sorting reorders every row and keeps the aria-sort state", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-local");
		const firstCell = section.locator("tbody tr").first().locator("td").first();
		const nameHeader = section.locator("thead th").first();

		await expect(nameHeader).toHaveAttribute("aria-sort", "ascending");
		const ascendingFirst = await firstCell.textContent();

		await nameHeader.getByRole("button").click();
		await expect(nameHeader).toHaveAttribute("aria-sort", "descending");
		const descendingFirst = await firstCell.textContent();

		expect(descendingFirst).not.toEqual(ascendingFirst);
		await expect(section.locator(".data-table-tfoot-summary")).toContainText("1-10 / 23");
	});

	test("selection emits data and survives page changes", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-selection");
		const output = page.getByTestId("selection-output");

		await section.locator("tbody tr", {hasText: "Row Z1"}).getByRole("checkbox").check();
		await expect(output).toContainText("Row Z1");

		await section.getByRole("button", {name: "Page 2"}).click();
		await section.locator("tbody tr", {hasText: "Row W4"}).getByRole("checkbox").check();
		await expect(output).toContainText("Row Z1");
		await expect(output).toContainText("Row W4");

		await section.getByRole("button", {name: "First page"}).click();
		await expect(section.locator("tbody tr", {hasText: "Row Z1"}).getByRole("checkbox")).toBeChecked();

		await section.screenshot({path: "e2e/screenshots/05-selection.png"});
	});

	test("select all checkbox covers the current page and goes indeterminate", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-selection");
		const headerCheckbox = section.locator("thead input[type=checkbox]");

		await headerCheckbox.check();
		await expect(section.locator("tbody input[type=checkbox]:checked")).toHaveCount(3);

		await section.locator("tbody tr").first().getByRole("checkbox").uncheck();
		await expect(headerCheckbox).toHaveJSProperty("indeterminate", true);
	});

	test("disabled action is not clickable", async ({page}) => {
		await openShowcase(page);
		const rows = page.getByTestId("section-all-types").locator("tbody tr");

		await expect(rows.nth(0).locator(".data-table-tbody-row-action").nth(1)).toBeEnabled();
		await expect(rows.nth(1).locator(".data-table-tbody-row-action").nth(1)).toBeDisabled();
	});

	test("sticky header and first column stay in place while scrolling", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-local");
		const scroller = section.locator(".table-responsive");

		await scroller.evaluate(x => x.scrollTop = 150);
		await scroller.evaluate(x => x.scrollLeft = 300);
		await page.waitForTimeout(150);

		const headerBox = await section.locator("thead th").first().boundingBox();
		const scrollerBox = await scroller.boundingBox();
		expect(Math.abs(headerBox.y - scrollerBox.y)).toBeLessThan(2);
		expect(Math.abs(headerBox.x - scrollerBox.x)).toBeLessThan(2);

		const clip = await section.boundingBox();
		await page.screenshot({path: "e2e/screenshots/02-sticky-scrolled.png", clip: clip});

		const headerOpacity = await section.locator("thead th").nth(3).evaluate(x => getComputedStyle(x).opacity);
		expect(headerOpacity).toEqual("1");
	});

	test("pagination controls stay reachable without horizontal scrolling", async ({page}) => {
		await openShowcase(page);
		const section = page.getByTestId("section-local");
		const footerBox = await section.locator(".data-table-tfoot").boundingBox();
		const wrapperBox = await section.locator(".data-table-wrapper").boundingBox();

		expect(footerBox.width).toBeLessThanOrEqual(wrapperBox.width + 1);
	});

	test("stacked layout labels every cell on a small screen", async ({page}) => {
		await page.setViewportSize({width: 390, height: 844});
		await openShowcase(page);
		const section = page.getByTestId("section-stacked");

		await expect(section.locator("thead th").first()).toBeHidden();
		await expect(section.locator(".data-table-column-menu-button")).toBeVisible();
		const label = await section.locator("tbody tr td[data-label]").first().evaluate(
			x => getComputedStyle(x, "::before").content
		);
		expect(label).toContain("Text");

		const progressBox = await section.locator("tbody tr").first().locator(".progress").boundingBox();
		expect(progressBox.width).toBeGreaterThan(40);

		const badgeBox = await section.locator("tbody tr").first().locator("span.badge").boundingBox();
		const cellBox = await section.locator("tbody tr").first().locator("td[data-label=Badge]").boundingBox();
		expect(badgeBox.width).toBeLessThan(cellBox.width / 2);

		await section.screenshot({path: "e2e/screenshots/07-stacked.png"});
	});
});
