import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const TOAST = ".toast";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto("/Showcase");
	await page.getByTestId("section-toasts").scrollIntoViewIfNeeded();
}

test.describe("toast", () => {

	test("every type gets its own colors and is removed after its duration", async ({page}) => {
		await openShowcase(page);

		const cases = [
			{testId: "toast-info", className: "bg-info", role: "status", live: "polite"},
			{testId: "toast-success", className: "bg-success", role: "status", live: "polite"},
			{testId: "toast-warning", className: "bg-warning", role: "status", live: "polite"},
			{testId: "toast-error", className: "bg-danger", role: "alert", live: "assertive"}
		];

		for (const item of cases) {
			await page.getByTestId(item.testId).click();
			const toast = page.locator(`${TOAST}.${item.className}`);
			await expect(toast).toBeVisible();
			await expect(toast).toHaveClass(/show/);
			await expect(toast).toHaveAttribute("role", item.role);
			await expect(toast).toHaveAttribute("aria-live", item.live);
			await expect(toast).toHaveCount(1);
			await expect(toast).toHaveCount(0, {timeout: 10000});
		}
	});

	test("a toast with a title can be dismissed by its close button", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-with-title").click();

		const toast = page.locator(TOAST);
		await expect(toast).toContainText("Toast title");
		await toast.locator(".btn-close").click();
		await expect(toast).toHaveCount(0);
	});

	test("a toast without a title can also be dismissed", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-info").click();

		const toast = page.locator(TOAST);
		await expect(toast).toBeVisible();
		await expect(toast.locator(".btn-close")).toHaveCount(1);
	});

	test("three toasts raised in the same tick stay independent", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-burst").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(3);

		const ids = await toasts.evaluateAll(elements => elements.map(element => element.id));
		expect(new Set(ids).size).toBe(3);

		await toasts.first().locator(".btn-close").click();
		await expect(toasts).toHaveCount(2);
	});

	test("stacked toasts never overlap each other", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-long").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(2);
		await expect(toasts.first()).toHaveClass(/show/);

		const boxes = await toasts.evaluateAll(elements => elements.map(element => element.getBoundingClientRect().toJSON()));
		const sorted = boxes.sort((first, second) => first.top - second.top);
		for (let index = 1; index < sorted.length; index++) {
			expect(sorted[index].top).toBeGreaterThanOrEqual(sorted[index - 1].bottom);
		}

		await page.screenshot({path: "e2e/screenshots/toast-stacked.png"});
	});

	test("toasts of different positions are offset within their own corner", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-top-left").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(2);
		await expect(toasts.first()).toHaveClass(/show/);

		const viewport = page.viewportSize();
		const topLeft = await toasts.last().boundingBox();
		expect(topLeft.y).toBeLessThan(40);
		expect(topLeft.x).toBeLessThan(40);

		const bottomRight = await toasts.first().boundingBox();
		expect(bottomRight.y + bottomRight.height).toBeGreaterThan(viewport.height - 40);

		await page.screenshot({path: "e2e/screenshots/toast-positions.png"});
	});

	test("a message is rendered as text instead of markup", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-markup").click();

		const toast = page.locator(TOAST);
		await expect(toast).toBeVisible();
		await expect(toast.locator("img")).toHaveCount(0);

		const executed = await page.evaluate(() => (window as any).toastMarkupExecuted === true);
		expect(executed).toBe(false);
	});

	test("a validation error lists each message on its own line", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-validation-error").click();

		const body = page.locator(`${TOAST} .toast-body`);
		await expect(body).toHaveClass(/ui-toast-text/);
		await expect(body).not.toContainText("<br");
		const innerText = await body.evaluate(element => (element as HTMLElement).innerText);
		expect(innerText).toBe("Email: Email is required.\nEmail is malformed.");
		await page.screenshot({path: "e2e/screenshots/toast-validation-error.png"});
	});

	test("an html message is rendered as markup when it is asked for", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-html").click();

		const body = page.locator(`${TOAST} .toast-body`);
		await expect(body.locator("b")).toHaveText("bold");
		await expect(body.locator("a")).toHaveAttribute("href", "https://angular.dev/");
		await page.screenshot({path: "e2e/screenshots/toast-html.png"});
	});

	test("an html message is sanitized before it is rendered", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-unsafe-html").click();

		const toast = page.locator(TOAST);
		const body = toast.locator(".toast-body");
		await expect(toast.locator(".toast-header")).toContainText("Unsafe HTML");
		await expect(body.locator("b")).toHaveText("Kept");
		await expect(body.locator("script")).toHaveCount(0);
		await expect(body.locator("[onerror]")).toHaveCount(0);
		await expect(body.locator("a")).toHaveAttribute("href", /^unsafe:/);
		await page.waitForTimeout(500);

		const executed = await page.evaluate(() => (window as any).toastHtmlExecuted === true);
		expect(executed).toBe(false);
	});

	test("the stack is capped and a queued toast takes the slot of a dismissed one", async ({page}) => {
		await openShowcase(page);
		await page.evaluate(() => {
			(window as any).maximumToastCount = 0;
			new MutationObserver(() => {
				let toastCount = document.querySelectorAll(".toast").length;
				(window as any).maximumToastCount = Math.max((window as any).maximumToastCount, toastCount);
			}).observe(document.body, {childList: true, subtree: true});
		});
		await page.getByTestId("toast-flood").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(5);
		await expect(toasts.first()).toContainText("Flood toast 1.");
		await expect(toasts.last()).toContainText("Flood toast 5.");

		await toasts.first().locator(".btn-close").click();
		await expect(toasts.last()).toContainText("Flood toast 6.");
		await expect(toasts.first()).toContainText("Flood toast 2.");
		await expect(toasts).toHaveCount(5);

		const maximumToastCount = await page.evaluate(() => (window as any).maximumToastCount);
		expect(maximumToastCount).toBe(5);
	});

	test("queued toasts are shown with their full duration after the visible ones expire", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-flood").click();

		const toasts = page.locator(TOAST);
		await expect(toasts.first()).toContainText("Flood toast 6.", {timeout: 10000});
		await expect(toasts).toHaveCount(5);
		await expect(toasts.last()).toContainText("Flood toast 10.");

		await page.waitForTimeout(2000);
		await expect(toasts).toHaveCount(5);
		await expect(toasts).toHaveCount(0, {timeout: 10000});
	});

	test("clearing removes the visible toasts and drops the queued ones", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-flood").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(5);
		await page.getByTestId("toast-clear").click();
		await expect(toasts).toHaveCount(0);

		await page.waitForTimeout(1000);
		await expect(toasts).toHaveCount(0);
		await expect(page.locator(".toast-container")).toHaveCount(0);
	});

	test("a dismissed toast is not removed twice by its own timer", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("toast-info").click();
		await page.getByTestId("toast-with-title").click();

		const toasts = page.locator(TOAST);
		await expect(toasts).toHaveCount(2);
		await toasts.first().locator(".btn-close").click();
		await expect(toasts).toHaveCount(1);

		await page.waitForTimeout(6000);
		await expect(toasts).toHaveCount(0);
		await expect(page.locator(".toast-container")).toHaveCount(0);
	});
});
