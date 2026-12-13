import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";

const MODAL = ".modal";
const BACKDROP = ".modal-backdrop";

async function openShowcase(page: Page): Promise<void> {
	await serveLocalizationDictionary(page);
	await page.goto("/Showcase");
	await page.getByTestId("section-modals").scrollIntoViewIfNeeded();
}

function readResult(page: Page) {
	return expect.poll(async () => {
		const text = await page.getByTestId("modal-output").textContent();
		return JSON.parse(text || "null");
	});
}

async function expectModalsRemoved(page: Page): Promise<void> {
	await expect(page.locator(MODAL)).toHaveCount(0);
	await expect(page.locator(BACKDROP)).toHaveCount(0);
}

test.describe("modal", () => {

	test("every type gets its own icon and resolves as confirmed by its button", async ({page}) => {
		await openShowcase(page);

		const cases = [
			{testId: "modal-info", iconClassName: "ti-info-circle", colorClassName: "text-info"},
			{testId: "modal-success", iconClassName: "ti-circle-check", colorClassName: "text-success"},
			{testId: "modal-warning", iconClassName: "ti-alert-triangle", colorClassName: "text-warning"},
			{testId: "modal-error", iconClassName: "ti-circle-x", colorClassName: "text-danger"},
			{testId: "modal-question", iconClassName: "ti-help-circle", colorClassName: "text-primary"}
		];

		for (const item of cases) {
			await page.getByTestId(item.testId).click();
			const modal = page.locator(MODAL);
			await expect(modal).toHaveClass(/show/);
			await expect(modal).toHaveAttribute("role", "dialog");
			await expect(modal).toHaveAttribute("aria-modal", "true");
			await expect(modal.locator(`.ui-modal-icon.${item.colorClassName} i.${item.iconClassName}`)).toBeVisible();
			await expect(modal.locator(".ui-modal-title")).toHaveText("Modal title");
			await expect(modal.locator(".ui-modal-confirm")).toHaveText("OK");

			await modal.locator(".ui-modal-confirm").click();
			await readResult(page).toMatchObject({isConfirmed: true, isDismissed: false});
			await expectModalsRemoved(page);
		}

		await page.getByTestId("modal-success").click();
		await expect(page.locator(MODAL)).toHaveClass(/show/);
		await page.waitForTimeout(500);
		await page.screenshot({path: "e2e/screenshots/modal-success.png"});
	});

	test("confirm resolves to true or false by the chosen button", async ({page}) => {
		await openShowcase(page);

		await page.getByTestId("modal-confirm").click();
		const modal = page.locator(MODAL);
		await expect(modal.locator(".ui-modal-confirm")).toHaveText("Yes");
		await expect(modal.locator(".ui-modal-confirm")).toHaveClass(/btn-danger/);
		await expect(modal.locator(".ui-modal-cancel")).toHaveText("No");
		await page.screenshot({path: "e2e/screenshots/modal-confirm.png"});
		await modal.locator(".ui-modal-confirm").click();
		await readResult(page).toEqual({isConfirmed: true});
		await expectModalsRemoved(page);

		await page.getByTestId("modal-confirm").click();
		await modal.locator(".ui-modal-cancel").click();
		await readResult(page).toEqual({isConfirmed: false});
	});

	test("confirm, deny and cancel resolve to their own results", async ({page}) => {
		await openShowcase(page);
		const modal = page.locator(MODAL);

		await page.getByTestId("modal-deny").click();
		await expect(modal.locator(".modal-footer .btn")).toHaveText(["Cancel", "Don't save", "Save"]);
		await modal.locator(".ui-modal-deny").click();
		await readResult(page).toMatchObject({isConfirmed: false, isDenied: true, isDismissed: false});
		await expectModalsRemoved(page);

		await page.getByTestId("modal-deny").click();
		await modal.locator(".ui-modal-cancel").click();
		await readResult(page).toMatchObject({isDismissed: true, dismissReason: "cancel"});
	});

	test("escape, the backdrop and the close button dismiss with their own reasons", async ({page}) => {
		await openShowcase(page);
		const modal = page.locator(MODAL);

		await page.getByTestId("modal-info").click();
		await expect(modal).toHaveClass(/show/);
		await page.keyboard.press("Escape");
		await readResult(page).toMatchObject({isDismissed: true, dismissReason: "escape"});
		await expectModalsRemoved(page);

		await page.getByTestId("modal-info").click();
		await expect(modal).toHaveClass(/show/);
		await page.mouse.click(10, 10);
		await readResult(page).toMatchObject({isDismissed: true, dismissReason: "backdrop"});
		await expectModalsRemoved(page);

		await page.getByTestId("modal-info").click();
		await modal.locator(".btn-close").click();
		await readResult(page).toMatchObject({isDismissed: true, dismissReason: "close"});
		await expectModalsRemoved(page);
	});

	test("a static modal ignores escape and the backdrop", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-static").click();

		const modal = page.locator(MODAL);
		await expect(modal).toHaveClass(/show/);
		await expect(modal.locator(".btn-close")).toHaveCount(0);
		await expect(modal.locator(".modal-header .modal-title")).toHaveText("Static modal");

		await page.keyboard.press("Escape");
		await expect(modal).toHaveClass(/modal-static/);
		await page.mouse.click(10, 10);
		await page.waitForTimeout(500);
		await expect(modal).toHaveCount(1);
		await expect(page.getByTestId("modal-output")).toHaveText("");

		await modal.locator(".ui-modal-confirm").click();
		await readResult(page).toMatchObject({isConfirmed: true});
	});

	test("a prompt checks the required rule and its validator before resolving the value", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-prompt").click();

		const modal = page.locator(MODAL);
		const input = modal.locator("input.form-control");
		const message = modal.locator(".ui-modal-validation-message");
		await expect(input).toBeFocused();
		await expect(modal.locator("label")).toHaveText("Name");

		await modal.locator(".ui-modal-confirm").click();
		await expect(message).toBeVisible();
		await expect(message).toHaveText("This field is required.");
		await expect(input).toHaveClass(/is-invalid/);

		await input.fill("Al");
		await expect(message).toBeHidden();
		await input.press("Enter");
		await expect(message).toHaveText("The name has to be at least three characters long.");
		await page.screenshot({path: "e2e/screenshots/modal-prompt-invalid.png"});

		await input.fill("Aragorn");
		await input.press("Enter");
		await readResult(page).toEqual({value: "Aragorn"});

		await page.getByTestId("modal-prompt").click();
		await modal.locator(".ui-modal-cancel").click();
		await readResult(page).toEqual({value: null});
	});

	test("a select resolves the value of the chosen option instead of its label", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-select").click();

		const select = page.locator(`${MODAL} select.form-select`);
		await expect(select.locator("option:checked")).toHaveText("True neutral");
		await select.selectOption({label: "Chaotic evil"});
		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await readResult(page).toMatchObject({isConfirmed: true, value: 3});
	});

	test("an async pre confirm shows the loading state, keeps the modal open on an error and resolves its own value", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-pre-confirm").click();

		const modal = page.locator(MODAL);
		const confirmButton = modal.locator(".ui-modal-confirm");
		const overlay = modal.locator(".modal-content .ui-spinner-overlay");
		await confirmButton.click();
		await expect(overlay).toBeVisible();
		await expect(overlay).toContainText("Loading");
		await expect(confirmButton).toBeDisabled();
		await expect(modal.locator(".ui-modal-cancel")).toBeDisabled();
		await expect(modal.locator("input")).toBeDisabled();
		await page.screenshot({path: "e2e/screenshots/modal-loading.png"});

		await page.keyboard.press("Escape");
		await expect(modal.locator(".ui-modal-validation-message")).toHaveText("This name is already taken.");
		await expect(overlay).toHaveCount(0);
		await expect(confirmButton).toBeEnabled();
		await expect(modal).toHaveCount(1);

		await modal.locator("input").fill("the fellowship");
		await confirmButton.click();
		await readResult(page).toMatchObject({isConfirmed: true, value: "THE FELLOWSHIP"});
	});

	for (const theme of ["light", "dark"] as const) {
		for (const device of ["desktop", "phone"] as const) {
			test(`the loading overlay fits the modal in the ${theme} theme on ${device}`, async ({page}) => {
				await page.setViewportSize(device === "desktop" ? {width: 1440, height: 900} : {width: 390, height: 844});
				await page.emulateMedia({colorScheme: theme});
				await openShowcase(page);
				await page.getByTestId("modal-pre-confirm").click();

				const modal = page.locator(MODAL);
				await modal.locator(".ui-modal-confirm").click();
				const overlay = modal.locator(".modal-content .ui-spinner-overlay");
				await expect(overlay).toBeVisible();
				const opacity = await overlay.evaluate(async element => {
					await Promise.all(element.getAnimations().map(animation => animation.finished));
					return getComputedStyle(element).opacity;
				});
				expect(opacity).toBe("1");
				await page.screenshot({path: `e2e/screenshots/modal-loading-${theme}-${device}.png`});
				await expect(overlay).toHaveCount(0);
			});
		}
	}

	test("a template is rendered with its data and confirms through its modal reference", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-template").click();

		const modal = page.locator(MODAL);
		await expect(modal.locator(".ui-modal-confirm")).toHaveCount(0);
		await expect(modal.getByTestId("modal-template-list").locator("li span")).toHaveText(["Slay the dragon", "Rescue the bard", "Find the lost tome"]);
		await expect(modal.getByTestId("modal-template-pick-0")).toBeFocused();
		await page.screenshot({path: "e2e/screenshots/modal-template.png"});

		await modal.getByTestId("modal-template-pick-1").click();
		await readResult(page).toMatchObject({isConfirmed: true, value: "Rescue the bard"});
		await expectModalsRemoved(page);
	});

	test("a component receives its inputs and hands its value back through the modal reference", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-component").click();

		const modal = page.locator(MODAL);
		await expect(modal.locator(".modal-dialog")).toHaveClass(/modal-lg/);
		await expect(modal.getByTestId("modal-character-name")).toHaveText("Aragorn");

		await modal.locator(".ui-modal-confirm").click();
		await expect(modal.locator(".ui-modal-validation-message")).toHaveText("This field is required.");

		await modal.getByTestId("modal-class-Wizard").click();
		await expect(modal.getByTestId("modal-class-Wizard")).toHaveClass(/btn-primary/);
		await expect(modal.locator(".ui-modal-validation-message")).toBeHidden();
		await page.screenshot({path: "e2e/screenshots/modal-component.png"});

		await modal.locator(".ui-modal-confirm").click();
		await readResult(page).toMatchObject({isConfirmed: true, value: {characterName: "Aragorn", className: "Wizard"}});
		await expectModalsRemoved(page);

		await page.getByTestId("modal-component").click();
		await modal.getByTestId("modal-quick-pick").click();
		await readResult(page).toMatchObject({isConfirmed: true, value: {characterName: "Aragorn", className: "Wizard"}});
	});

	test("a timer dismisses the modal by itself while its progress bar runs out", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-timer").click();

		const modal = page.locator(MODAL);
		await expect(modal.locator(".modal-footer")).toHaveCount(0);
		await expect(modal.locator(".ui-modal-timer-bar")).toHaveAttribute("style", /width: 0%/);
		await readResult(page).toMatchObject({isDismissed: true, dismissReason: "timer"});
		await expectModalsRemoved(page);
	});

	test("a modal raised while another one is open waits for it to close", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-queue").click();

		const modal = page.locator(MODAL);
		await expect(modal).toHaveCount(1);
		await expect(modal).toContainText("First queued modal.");
		await expect(page.locator(BACKDROP)).toHaveCount(1);

		await modal.locator(".ui-modal-confirm").click();
		await expect(modal).toHaveCount(1);
		await expect(modal).toContainText("Second queued modal.");
		await expect(modal).toHaveClass(/show/);

		await modal.locator(".ui-modal-confirm").click();
		await expectModalsRemoved(page);
	});

	test("closing by code dismisses the open modal and opens the next one in the queue", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-close").click();

		const modal = page.locator(MODAL);
		await expect(modal).toContainText("Closed by code");
		await expect(page.getByTestId("modal-output")).toHaveText("");

		await readResult(page).toEqual({isDismissed: true, dismissReason: "programmatic"});
		await expect(modal).toHaveCount(1);
		await expect(modal).toContainText("Next in queue");
		await expect(modal).toHaveClass(/show/);

		await modal.locator(".ui-modal-confirm").click();
		await expectModalsRemoved(page);
	});

	test("clearing by code dismisses the open modal and every queued one", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-clear").click();

		const modal = page.locator(MODAL);
		await expect(modal).toHaveCount(1);
		await expect(modal).toContainText("Queued modal 1.");

		await readResult(page).toEqual({dismissReasons: ["programmatic", "programmatic", "programmatic"], isVisible: false});
		await expectModalsRemoved(page);

		await page.waitForTimeout(1000);
		await expectModalsRemoved(page);
		await expect(page.locator("body")).not.toHaveClass(/modal-open/);
		const overflow = await page.locator("body").evaluate(element => element.style.overflow);
		expect(overflow).toBe("");
	});

	test("a text and a title are rendered as text instead of markup", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-markup").click();

		const modal = page.locator(MODAL);
		await expect(modal).toBeVisible();
		await expect(modal.locator("img, b")).toHaveCount(0);
		await expect(modal.locator(".ui-modal-title")).toHaveText("<b>Markup</b>");

		const executed = await page.evaluate(() => (window as any).modalMarkupExecuted === true);
		expect(executed).toBe(false);
	});

	test("an html body is rendered as markup", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-html").click();

		const html = page.locator(`${MODAL} .ui-modal-html`);
		await expect(html.locator("b")).toHaveText("bold");
		await expect(html.locator("i")).toHaveText("italic");
		await expect(html.locator("a")).toHaveAttribute("href", "https://angular.dev/");
		await expect(html.locator("li")).toHaveCount(2);
		await expect(page.locator(MODAL)).toHaveAttribute("aria-describedby", /-html$/);
		await page.waitForTimeout(500);
		await page.screenshot({path: "e2e/screenshots/modal-html.png"});
	});

	test("an html body is sanitized before it is rendered", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-unsafe-html").click();

		const html = page.locator(`${MODAL} .ui-modal-html`);
		await expect(html.locator("b")).toHaveText("Kept");
		await expect(html.locator("script")).toHaveCount(0);
		await expect(html.locator("[onerror]")).toHaveCount(0);
		await expect(html.locator("a")).toHaveAttribute("href", /^unsafe:/);
		await page.waitForTimeout(500);

		const executed = await page.evaluate(() => (window as any).modalHtmlExecuted === true);
		expect(executed).toBe(false);
	});

	test("focus is kept inside the modal and given back to the trigger after it closes", async ({page}) => {
		await openShowcase(page);
		const trigger = page.getByTestId("modal-deny");
		await trigger.click();

		const modal = page.locator(MODAL);
		await expect(modal.locator(".ui-modal-confirm")).toBeFocused();
		for (let index = 0; index < 6; index++) {
			await page.keyboard.press("Tab");
			const hasFocus = await modal.evaluate(element => element.contains(document.activeElement));
			expect(hasFocus).toBe(true);
		}
		for (let index = 0; index < 6; index++) {
			await page.keyboard.press("Shift+Tab");
			const hasFocus = await modal.evaluate(element => element.contains(document.activeElement));
			expect(hasFocus).toBe(true);
		}

		await page.keyboard.press("Escape");
		await expectModalsRemoved(page);
		await expect(trigger).toBeFocused();
	});

	test("the dialog is labelled by its title and described by its text", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-info").click();

		const modal = page.locator(MODAL);
		await expect(modal).toHaveAttribute("role", "dialog");
		await expect(modal).toHaveAttribute("aria-modal", "true");
		const titleId = await modal.getAttribute("aria-labelledby");
		const textId = await modal.getAttribute("aria-describedby");
		await expect(page.locator(`#${titleId}`)).toHaveText("Modal title");
		await expect(page.locator(`#${textId}`)).toHaveText("Name modal body.");
	});

	for (const device of ["desktop", "phone"] as const) {
		test(`the modal drops in and out before it is removed on ${device}`, async ({page}) => {
			await page.setViewportSize(device === "desktop" ? {width: 1440, height: 900} : {width: 390, height: 844});
			await openShowcase(page);
			await page.getByTestId("modal-info").click();

			const modal = page.locator(MODAL);
			await expect(modal).toHaveClass(/ui-drop-enter/);
			await expect(page.locator(BACKDROP)).toHaveClass(/ui-fade-enter/);
			await expect(modal).not.toHaveClass(/ui-drop-enter/);

			await modal.locator(".ui-modal-confirm").click();
			await expect(page.locator(`${MODAL}.show`)).toHaveCount(0);
			await expect(modal).toHaveClass(/ui-drop-leave/);
			await expectModalsRemoved(page);
			await expect(page.locator("app-ui-modal")).toHaveCount(0);
		});
	}

	test("with reduced motion the modal is neither animated nor kept after it closes", async ({page}) => {
		await page.emulateMedia({reducedMotion: "reduce"});
		await openShowcase(page);
		await page.getByTestId("modal-info").click();

		const modal = page.locator(MODAL);
		await expect(modal).toBeVisible();
		const animationName = await modal.evaluate(element => getComputedStyle(element).animationName);
		expect(animationName).toBe("none");

		await modal.locator(".ui-modal-confirm").click();
		await expectModalsRemoved(page);
		await expect(page.locator("app-ui-modal")).toHaveCount(0);
	});

	test("a modal whose closing animation is removed before it starts is removed and lets the next one open", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-info").click();
		const modal = page.locator(MODAL);
		await expect(modal).toBeVisible();
		await expect(modal).not.toHaveClass(/ui-drop-enter/);
		await modal.evaluate(element => {
			const observer = new MutationObserver(() => {
				if (element.classList.contains("ui-drop-leave")) {
					observer.disconnect();
					const style = document.createElement("style");
					style.textContent = ".ui-drop-leave { animation: none !important; }";
					document.head.appendChild(style);
				}
			});
			observer.observe(element, {attributes: true, attributeFilter: ["class"]});
		});

		await modal.locator(".ui-modal-confirm").click();
		await expectModalsRemoved(page);
		await expect(page.locator("app-ui-modal")).toHaveCount(0);

		await page.getByTestId("modal-info").click();
		await expect(page.locator(`${MODAL}.show`)).toBeVisible();
	});

	test("the page scroll is locked while a modal is open and released after it closes", async ({page}) => {
		await openShowcase(page);
		await page.getByTestId("modal-info").click();

		const body = page.locator("body");
		await expect(body).toHaveClass(/modal-open/);
		let overflow = await body.evaluate(element => element.style.overflow);
		expect(overflow).toBe("hidden");

		await page.locator(`${MODAL} .ui-modal-confirm`).click();
		await expectModalsRemoved(page);
		await expect(body).not.toHaveClass(/modal-open/);
		overflow = await body.evaluate(element => element.style.overflow);
		expect(overflow).toBe("");
	});
});