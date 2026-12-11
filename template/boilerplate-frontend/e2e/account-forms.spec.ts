import {test, expect, Page} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, problem, serveBotChallenge, serveNotificationHub, validationProblem} from "./api-fixture";

const CASES = [
	{
		culture: "en",
		labels: {password: "Password", newPassword: "New Password", confirmPassword: "Confirm Password", currentPassword: "Current Password"}
	},
	{
		culture: "tr",
		labels: {password: "Parola", newPassword: "Yeni Parola", confirmPassword: "Parola Tekrarı", currentPassword: "Mevcut Parola"}
	}
];

async function openPage(page: Page, culture: string, url: string, isAuthenticated: boolean = false): Promise<() => number> {
	await serveLocalizationDictionary(page);
	await serveNotificationHub(page);
	const challengeCount = await serveBotChallenge(page);
	await page.addInitScript(({culture, isAuthenticated}) => {
		localStorage.setItem("culture", JSON.stringify(culture));
		if (isAuthenticated) {
			sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
			sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userName: "tester", permissions: ["Identity.Account.ChangePassword"]}));
		}
	}, {culture, isAuthenticated});
	await page.goto(url);
	return challengeCount;
}

async function expectLabel(page: Page, inputId: string, text: string): Promise<void> {
	await expect(page.locator(`label[for='${inputId}']`)).toHaveText(text);
}

async function expectNoErrorText(page: Page): Promise<void> {
	await expect(page.locator("form")).not.toContainText(/do not match|not correct|eşleşmiyor|doğru değil/);
}

async function submitRegisterWithResponse(page: Page, response: ApiResponse): Promise<void> {
	await page.route("**/Identity/Account/Register", route => route.fulfill(response));
	await submitRegisterForm(page);
}

async function submitRegisterForm(page: Page): Promise<void> {
	await openPage(page, "en", "/Home/Register");

	await page.locator("#firstName").fill("Bilbo");
	await page.locator("#lastName").fill("Baggins");
	await page.locator("#userName").fill("bilbo");
	await page.locator("#email").fill("bilbo@example.com");
	await page.locator("#password").fill("Aa1!aaaa");
	await page.locator("#confirmPassword").fill("Bb2!bbbb");
	await page.getByRole("button", {name: "Register"}).click();
}

test.describe("account forms", () => {

	test("a validation error of a field is shown under its input instead of a toast", async ({page}) => {
		await submitRegisterWithResponse(page, validationProblem({ConfirmPassword: ["Password and Confirmation Password do not match!"]}));

		await expect(page.locator("#confirmPassword")).toHaveClass(/is-invalid/);
		await expect(page.locator("#confirmPassword + app-validation-message .invalid-feedback")).toHaveText("Password and Confirmation Password do not match!");
		await expect(page.locator("#password")).not.toHaveClass(/is-invalid/);
		await expect(page.locator(".toast")).toHaveCount(0);
	});

	test("a field with an empty error list in the model state stays valid", async ({page}) => {
		await submitRegisterWithResponse(page, validationProblem({Password: [], ConfirmPassword: ["Password and Confirmation Password do not match!"]}));

		await expect(page.locator("#confirmPassword")).toHaveClass(/is-invalid/);
		await expect(page.locator("#password")).not.toHaveClass(/is-invalid/);
		await expect(page.locator(".toast")).toHaveCount(0);

		await page.locator("#confirmPassword").fill("Aa1!aaaa");

		await expect(page.getByRole("button", {name: "Register"})).toBeEnabled();
	});

	test("every validation error of a field is listed under its input", async ({page}) => {
		await submitRegisterWithResponse(page, validationProblem({Email: ["The Email field is not a valid e-mail address.", "The Email field must be at most 256 characters long."]}));

		const messages = page.locator("#email + app-validation-message .invalid-feedback > div");
		await expect(messages).toHaveText(["The Email field is not a valid e-mail address.", "The Email field must be at most 256 characters long."]);
		await expect(page.locator("#email")).toHaveClass(/is-invalid/);
	});

	test("editing a field clears its validation error", async ({page}) => {
		await submitRegisterWithResponse(page, validationProblem({ConfirmPassword: ["Password and Confirmation Password do not match!"]}));
		await expect(page.locator("#confirmPassword")).toHaveClass(/is-invalid/);
		await expect(page.getByRole("button", {name: "Register"})).toBeDisabled();

		await page.locator("#confirmPassword").fill("Aa1!aaaa");

		await expect(page.locator("#confirmPassword")).not.toHaveClass(/is-invalid/);
		await expect(page.locator("#confirmPassword + app-validation-message .invalid-feedback")).toHaveCount(0);
		await expect(page.getByRole("button", {name: "Register"})).toBeEnabled();
	});

	test("a validation error without a matching field is shown in the toast", async ({page}) => {
		await submitRegisterWithResponse(page, validationProblem({General: ["Something went wrong!"]}));

		const toast = page.locator(".toast");
		await expect(toast).toHaveCount(1);
		await expect(toast).toHaveClass(/bg-danger/);
		await expect(toast.locator(".toast-body")).toHaveText("General: Something went wrong!");
		await expect(page.locator(".is-invalid")).toHaveCount(0);
	});

	test("the detail of a problem is shown in the toast", async ({page}) => {
		await submitRegisterWithResponse(page, problem("This user name is already taken!", 409));

		await expect(page.locator(".toast .toast-body")).toHaveText("This user name is already taken!");
	});

	test("a server error is shown in the toast together with its trace id", async ({page}) => {
		await submitRegisterWithResponse(page, problem("An unexpected error occurred, please try again.", 500, {traceId: "4bf92f3577b34da6a3ce929d0e0e4736"}));

		await expect(page.locator(".toast .toast-body")).toHaveText("An unexpected error occurred, please try again. Trace ID: 4bf92f3577b34da6a3ce929d0e0e4736");
	});

	test("a server error without a json body falls back to the unexpected error message", async ({page}) => {
		await page.route("**/Identity/Account/Register", route => route.fulfill({status: 502, contentType: "text/html", body: "<html>Bad Gateway</html>"}));
		await submitRegisterForm(page);

		await expect(page.locator(".toast")).toHaveClass(/bg-danger/);
		await expect(page.locator(".toast .toast-body")).toHaveText("An unexpected error occurred, please try again.");
	});

	test("the forms wait for the bot check and send its payload once", async ({page}) => {
		const bodies: any[] = [];
		await page.route("**/Identity/Account/Register", route => {
			bodies.push(route.request().postDataJSON());
			return route.fulfill(problem("This user name is already taken!", 409));
		});
		const challengeCount = await openPage(page, "en", "/Home/Register");
		await page.locator("#firstName").fill("Bilbo");
		await page.locator("#lastName").fill("Baggins");
		await page.locator("#userName").fill("bilbo");
		await page.locator("#email").fill("bilbo@example.com");
		await page.locator("#password").fill("Aa1!aaaa");
		await page.locator("#confirmPassword").fill("Aa1!aaaa");

		await expect(page.getByTestId("bot-check").locator("altcha-widget")).toBeVisible();
		await expect(page.getByRole("button", {name: "Register"})).toBeEnabled();
		await page.getByRole("button", {name: "Register"}).click();
		await expect(page.locator(".toast .toast-body")).toHaveText("This user name is already taken!");
		await expect.poll(challengeCount).toBe(2);
		await expect(page.getByRole("button", {name: "Register"})).toBeEnabled();
		await page.getByRole("button", {name: "Register"}).click();

		await expect.poll(() => bodies.length).toBe(2);
		const payloads = bodies.map(body => JSON.parse(Buffer.from(body.altcha, "base64").toString("utf8")));
		expect(payloads[0].solution.counter).toBe(2);
		expect(payloads[0].challenge.parameters.nonce).not.toBe(payloads[1].challenge.parameters.nonce);
	});

	test("the bot check follows the language of the page", async ({page}) => {
		await openPage(page, "tr", "/Home/ForgotPassword");

		await expect(page.getByTestId("bot-check").locator("altcha-widget")).toHaveAttribute("language", "tr");
		await page.locator("#email").fill("bilbo@example.com");
		await expect(page.getByRole("button", {name: "Sıfırlama Bağlantısı Gönder"})).toBeEnabled();
	});

	test("a rate limited request shows the too many requests message", async ({page}) => {
		await page.route("**/Identity/Account/ForgotPassword", route => route.fulfill({
			...problem("Too many requests were made. Please try again later.", 429),
			headers: {"Retry-After": "900"}
		}));
		await openPage(page, "en", "/Home/ForgotPassword");

		await page.locator("#email").fill("bilbo@example.com");
		await page.getByRole("button", {name: "Send Reset Link"}).click();

		await expect(page.locator(".toast")).toHaveClass(/bg-danger/);
		await expect(page.locator(".toast .toast-body")).toHaveText("Too many requests were made. Please try again later.");
	});

	test("a problem without any message shows the unexpected error instead of an empty toast", async ({page}) => {
		await submitRegisterWithResponse(page, {status: 422, contentType: "application/problem+json", body: JSON.stringify({status: 422})});

		const toast = page.locator(".toast");
		await expect(toast).toHaveCount(1);
		await expect(toast.locator(".toast-body")).toHaveText("An unexpected error occurred, please try again.");
	});

	test("a field shows no client validation error before it is touched", async ({page}) => {
		await openPage(page, "en", "/Home/Register");

		await expect(page.locator(".is-invalid")).toHaveCount(0);
		await expect(page.locator(".invalid-feedback")).toHaveCount(0);
		await expect(page.getByRole("button", {name: "Register"})).toBeDisabled();
	});

	test("a required field that is left empty shows its error under it", async ({page}) => {
		await openPage(page, "en", "/Home/Register");

		await page.locator("#firstName").focus();
		await page.locator("#lastName").focus();

		await expect(page.locator("#firstName")).toHaveClass(/is-invalid/);
		await expect(page.locator("#firstName + app-validation-message .invalid-feedback")).toHaveText("This field is required.");
	});

	test("a short password shows the minimum length under it", async ({page}) => {
		await openPage(page, "en", "/Home/Register");

		await page.locator("#password").fill("Aa1!");
		await page.locator("#password").blur();

		await expect(page.locator("#password")).toHaveClass(/is-invalid/);
		await expect(page.locator("#password + app-validation-message .invalid-feedback")).toHaveText("This field must be at least 8 characters long.");

		await page.locator("#password").fill("Aa1!aaaa");

		await expect(page.locator("#password")).not.toHaveClass(/is-invalid/);
		await expect(page.locator("#password + app-validation-message .invalid-feedback")).toHaveCount(0);
	});

	test("a password without every character kind shows the password rule under it", async ({page}) => {
		await openPage(page, "en", "/Home/Register");

		await page.locator("#password").fill("aaaaaaaa");
		await page.locator("#password").blur();

		await expect(page.locator("#password + app-validation-message .invalid-feedback")).toHaveText("Password must contain a lower character and an upper character and a digit and a symbol!");

		await page.locator("#password").fill("Aa1!aaaa");

		await expect(page.locator("#password")).not.toHaveClass(/is-invalid/);
	});

	test("every broken rule of a field is listed under it", async ({page}) => {
		await openPage(page, "en", "/Home/ResetPassword?userId=1&token=abc");

		await page.locator("#password").fill("aaaa");
		await page.locator("#password").blur();

		await expect(page.locator("#password + app-validation-message .invalid-feedback > div")).toHaveText([
			"This field must be at least 8 characters long.",
			"Password must contain a lower character and an upper character and a digit and a symbol!"
		]);
	});

	test("a malformed email shows the email rule under it", async ({page}) => {
		await openPage(page, "en", "/Home/Login");

		await page.locator("#email").fill("bilbo");
		await page.locator("#email").blur();

		await expect(page.locator("#email + app-validation-message .invalid-feedback")).toHaveText("Please enter a valid email address.");
	});

	test("a field cannot be longer than its maximum length", async ({page}) => {
		await openPage(page, "en", "/Home/Register");

		await page.locator("#firstName").fill("a".repeat(40));

		await expect(page.locator("#firstName")).toHaveValue("a".repeat(32));
	});

	test("the client validation errors are localized", async ({page}) => {
		await openPage(page, "tr", "/Home/ChangePassword", true);

		await page.locator("#newPassword").fill("Aa1!");
		await page.locator("#newPassword").blur();

		await expect(page.locator("#newPassword + app-validation-message .invalid-feedback")).toHaveText("Bu alan en az 8 karakter olmalıdır.");
	});

	for (const item of CASES) {

		test(`the register labels are texts instead of error messages in ${item.culture}`, async ({page}) => {
			await openPage(page, item.culture, "/Home/Register");

			await expectLabel(page, "password", item.labels.password);
			await expectLabel(page, "confirmPassword", item.labels.confirmPassword);
			await expectNoErrorText(page);
		});

		test(`the reset password labels are texts instead of error messages in ${item.culture}`, async ({page}) => {
			await openPage(page, item.culture, "/Home/ResetPassword?userId=1&token=abc");

			await expectLabel(page, "password", item.labels.newPassword);
			await expectLabel(page, "confirmPassword", item.labels.confirmPassword);
			await expectNoErrorText(page);
		});

		test(`the change password labels are texts instead of error messages in ${item.culture}`, async ({page}) => {
			await openPage(page, item.culture, "/Home/ChangePassword", true);

			await expectLabel(page, "currentPassword", item.labels.currentPassword);
			await expectLabel(page, "newPassword", item.labels.newPassword);
			await expectLabel(page, "confirmPassword", item.labels.confirmPassword);
			await expectNoErrorText(page);
		});
	}
});
