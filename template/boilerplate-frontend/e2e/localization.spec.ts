import {test, expect} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

test.describe("localization", () => {

	test.beforeEach(async ({page}) => {
		await serveLocalizationDictionary(page);
	});

	test("defaults to English and renders dictionary texts", async ({page}) => {
		await page.goto("/Showcase");
		const empty = page.getByTestId("section-empty");

		await expect(empty.locator(".data-table-tbody-empty")).toContainText("No records found");
		await expect(page.locator("nav .dropdown-toggle")).toContainText("en");
	});

	test("switches to Turkish and keeps it after a reload", async ({page}) => {
		await page.goto("/Showcase");
		await page.locator("nav .dropdown-toggle").click();
		await page.getByRole("button", {name: "Türkçe"}).click();

		await expect(page.locator("nav .dropdown-toggle")).toContainText("tr");
		await expect(page.getByTestId("section-empty").locator(".data-table-tbody-empty")).toContainText("Kayıt bulunamadı");

		const storedCulture = await page.evaluate(() => localStorage.getItem("culture"));
		expect(storedCulture).toContain("tr");

		await page.reload();
		await expect(page.getByTestId("section-empty").locator(".data-table-tbody-empty")).toContainText("Kayıt bulunamadı");
	});

	test("sets the document language to the active culture", async ({page}) => {
		await page.goto("/Showcase");
		await expect(page.locator("html")).toHaveAttribute("lang", "en");

		await page.locator("nav .dropdown-toggle").click();
		await page.getByRole("button", {name: "Türkçe"}).click();

		await expect(page.locator("html")).toHaveAttribute("lang", "tr");
	});

	test("renders a missing key as humanized words in brackets", async ({page}) => {
		await page.goto("/Showcase");

		await expect(page.getByTestId("missing-key-sample")).toHaveText("[This Key Is Missing]");
	});

	test("formats dates and numbers with the active locale", async ({page}) => {
		await page.goto("/Showcase");
		const firstRow = page.getByTestId("section-all-types").locator("tbody tr").first();
		const englishNumber = await firstRow.locator("td").nth(1).textContent();

		await page.locator("nav .dropdown-toggle").click();
		await page.getByRole("button", {name: "Türkçe"}).click();
		await expect(page.locator("nav .dropdown-toggle")).toContainText("tr");

		const turkishNumber = await page.getByTestId("section-all-types").locator("tbody tr").first().locator("td").nth(1).textContent();
		expect(englishNumber.trim()).toEqual("3.14");
		expect(turkishNumber.trim()).toEqual("3,14");
	});
});
