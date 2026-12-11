import {test, expect, Page} from "@playwright/test";
import {createUser, futureTime, openUsersPage, userRow} from "./users-fixture";
import {validationProblem} from "./api-fixture";

const MODAL = ".modal.show";
const SAVE_BUTTON = `${MODAL} button[type='submit']`;
const CANCEL_BUTTON = `${MODAL} button[type='button'].btn-secondary`;

async function openCreateModal(page: Page): Promise<void> {
	await page.getByRole("button", {name: "Create"}).click();
	await expect(page.locator(`${MODAL} #firstName`)).toBeVisible();
}

async function openEditModal(page: Page, name: string): Promise<void> {
	await userRow(page, name).getByRole("button", {name: "Edit"}).click();
	await expect(page.locator(`${MODAL} #firstName`)).toBeVisible();
}

async function fillRequiredFields(page: Page): Promise<void> {
	await page.locator("#firstName").fill("Bilbo");
	await page.locator("#lastName").fill("Baggins");
	await page.locator("#userName").fill("bilbo");
	await page.locator("#email").fill("bilbo@shire.me");
}

test.describe("user form", () => {

	test("creating a user sends the fields with the default settings", async ({page}) => {
		const api = await openUsersPage(page);
		await openCreateModal(page);

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Create");
		await expect(page.locator(`${MODAL} .modal-dialog`)).toHaveClass(/modal-lg/);
		await expect(page.locator("#passwordHint")).toHaveCount(0);
		await expect(page.locator("#isEmailConfirmed")).toBeChecked();
		await expect(page.locator("#isEmailEnabled")).toBeChecked();
		await expect(page.locator("#isLockoutEnabled")).toBeChecked();
		await expect(page.locator("#isSmsEnabled")).not.toBeChecked();
		await expect(page.locator(`${MODAL} .user-form-lockout`)).toHaveCount(0);
		await expect(page.locator(`${MODAL} .user-form-two-factor`)).toHaveCount(0);

		await fillRequiredFields(page);
		await page.locator("#phoneNumber").fill("+905550001122");
		await page.locator("#password").fill("Passw0rd!");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		await expect(page.locator(".toast.bg-success")).toContainText("'Bilbo Baggins' is saved successfully.");
		expect(api.saveBodies).toEqual([{
			firstName: "Bilbo",
			lastName: "Baggins",
			userName: "bilbo",
			email: "bilbo@shire.me",
			phoneNumber: "+905550001122",
			password: "Passw0rd!",
			isEmailEnabled: true,
			isSmsEnabled: false,
			isEmailConfirmed: true,
			isPhoneNumberConfirmed: false,
			isTwoFactorCleared: false,
			isLockoutEnabled: true,
			isLockoutCleared: false
		}]);
	});

	test("a new user needs a password which follows the rule", async ({page}) => {
		await openUsersPage(page);
		await openCreateModal(page);
		await fillRequiredFields(page);

		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
		await page.locator("#password").fill("password1");
		await page.locator("#password").blur();
		await expect(page.locator("#password")).toHaveClass(/is-invalid/);
		await expect(page.locator(MODAL)).toContainText("Password must contain a lower character");
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();

		await page.locator("#password").fill("Passw0rd!");
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();
	});

	test("the required fields and the email format are checked", async ({page}) => {
		await openUsersPage(page);
		await openCreateModal(page);

		await page.locator("#email").fill("not-an-email");
		await page.locator("#firstName").focus();
		await page.locator("#lastName").focus();
		await page.locator("#firstName").blur();

		await expect(page.locator("#email")).toHaveClass(/is-invalid/);
		await expect(page.locator("#firstName")).toHaveClass(/is-invalid/);
		await expect(page.locator(SAVE_BUTTON)).toBeDisabled();
	});

	test("editing a user fills the form and keeps the password when it is left empty", async ({page}) => {
		const api = await openUsersPage(page);
		await openEditModal(page, "Aragorn Elessar");

		await expect(page.locator(`${MODAL} .modal-title`)).toHaveText("Update");
		await expect(page.locator("#firstName")).toHaveValue("Aragorn");
		await expect(page.locator("#email")).toHaveValue("ranger@north.me");
		await expect(page.locator("#phoneNumber")).toHaveValue("+905551112233");
		await expect(page.locator("#password")).toHaveValue("");
		await expect(page.locator("#passwordHint")).toHaveText("Leave empty to keep the current password.");
		await expect(page.locator("#password")).toHaveAttribute("aria-describedby", "passwordHint");
		await expect(page.locator(SAVE_BUTTON)).toBeEnabled();

		await page.locator("#lastName").fill("Telcontar");
		await page.locator("label[for='isEmailEnabled']").click();
		await page.locator("label[for='isSmsEnabled']").click();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toHaveLength(1);
		expect(api.saveBodies[0]).toMatchObject({id: 2, firstName: "Aragorn", lastName: "Telcontar", isEmailEnabled: false, isSmsEnabled: true, isLockoutCleared: false});
		expect(api.saveBodies[0]).not.toHaveProperty("password");
	});

	test("a new password can be set while editing", async ({page}) => {
		const api = await openUsersPage(page);
		await openEditModal(page, "Aragorn Elessar");

		await page.locator("#password").fill("N3w-Passw0rd");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies[0].password).toBe("N3w-Passw0rd");
	});

	test("a locked user can be unlocked", async ({page}) => {
		const api = await openUsersPage(page);
		await openEditModal(page, "Lars Locked");

		const lockout = page.locator(`${MODAL} .user-form-lockout`);
		await expect(lockout).toContainText(/Locked until \d{4}-\d{2}-\d{2} \d{2}:\d{2}/);
		await expect(lockout).toHaveAttribute("role", "status");
		await page.locator("label[for='isLockoutCleared']").click();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies[0]).toMatchObject({id: 4, isLockoutCleared: true});
	});

	test("the two-factor authentication of a user can be turned off", async ({page}) => {
		const api = await openUsersPage(page);
		api.listRows = [createUser(6, {firstName: "Frodo", lastName: "Baggins", isTwoFactorEnabled: true}), createUser(7, {firstName: "Sam", lastName: "Gamgee"})];
		await page.reload();
		await openEditModal(page, "Sam Gamgee");
		await expect(page.locator(`${MODAL} .user-form-two-factor`)).toHaveCount(0);
		await page.locator(CANCEL_BUTTON).click();
		await expect(page.locator(MODAL)).toHaveCount(0);

		await openEditModal(page, "Frodo Baggins");
		const twoFactor = page.locator(`${MODAL} .user-form-two-factor`);
		await expect(twoFactor).toContainText("Two-factor authentication: On");
		await expect(twoFactor).toHaveAttribute("role", "status");
		await expect(page.locator("#isTwoFactorCleared")).not.toBeChecked();
		await page.locator("label[for='isTwoFactorCleared']").click();
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies[0]).toMatchObject({id: 6, isTwoFactorCleared: true});
	});

	test("failed logins without a lockout can be reset", async ({page}) => {
		const api = await openUsersPage(page);
		api.listRows = [createUser(6, {firstName: "Frodo", lastName: "Baggins", accessFailedCount: 2})];
		await page.reload();
		await openEditModal(page, "Frodo Baggins");

		await expect(page.locator(`${MODAL} .user-form-lockout`)).toContainText("2 failed logins");
	});

	test("the server errors are shown under their fields and the form stays open", async ({page}) => {
		const api = await openUsersPage(page);
		api.saveResponse = validationProblem({Email: ["This email is already taken!"], UserName: ["This user name is already taken!"]});
		await openCreateModal(page);
		await fillRequiredFields(page);
		await page.locator("#password").fill("Passw0rd!");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(1);
		await expect(page.locator("#email")).toHaveClass(/is-invalid/);
		await expect(page.locator("#userName")).toHaveClass(/is-invalid/);
		await expect(page.locator(MODAL)).toContainText("This email is already taken!");
		await expect(page.locator(MODAL)).toContainText("This user name is already taken!");
		await expect(page.locator("#firstName")).toHaveValue("Bilbo");
	});

	test("the form is locked while it is saving", async ({page}) => {
		const api = await openUsersPage(page);
		api.saveDelayMs = 1500;
		await openEditModal(page, "Aragorn Elessar");
		await page.locator(SAVE_BUTTON).click();

		await expect(page.locator(`${SAVE_BUTTON} .spinner-border`)).toBeVisible();
		await expect(page.locator("#firstName")).toBeDisabled();
		await expect(page.locator("#isEmailConfirmed")).toBeDisabled();
		await expect(page.locator(CANCEL_BUTTON)).toBeDisabled();
		await page.keyboard.press("Escape");
		await expect(page.locator(MODAL)).toHaveCount(1);

		await expect(page.locator(MODAL)).toHaveCount(0, {timeout: 3000});
		expect(api.saveBodies).toHaveLength(1);
	});

	test("a cancelled edit sends nothing and a backdrop click does not close the form", async ({page}) => {
		const api = await openUsersPage(page);
		await openEditModal(page, "Aragorn Elessar");
		await page.locator("#firstName").fill("Changed");

		await page.mouse.click(5, 5);
		await expect(page.locator(MODAL)).toHaveCount(1);
		await page.locator(CANCEL_BUTTON).click();

		await expect(page.locator(MODAL)).toHaveCount(0);
		expect(api.saveBodies).toEqual([]);
		await expect(userRow(page, "Aragorn Elessar")).toBeVisible();
	});

	test("the switches can be used with the keyboard", async ({page}) => {
		await openUsersPage(page);
		await openCreateModal(page);

		await page.locator("#isPhoneNumberConfirmed").focus();
		await page.keyboard.press("Space");
		await expect(page.locator("#isPhoneNumberConfirmed")).toBeChecked();
		await expect(page.locator("#isPhoneNumberConfirmed")).toHaveAttribute("role", "switch");
	});

	test("the form is translated", async ({page}) => {
		await openUsersPage(page);
		await expect(page.locator(".data-table-tbody-row")).toHaveCount(4);
		await page.evaluate(() => localStorage.setItem("culture", JSON.stringify("tr")));
		await page.reload();
		await userRow(page, "Lars Locked").getByRole("button", {name: "Düzenle"}).click();

		await expect(page.locator(`${MODAL} legend`)).toHaveText("Ayarlar");
		await expect(page.locator("label[for='isLockoutEnabled']")).toHaveText("Hatalı girişlerde kilitle");
		await expect(page.locator("#passwordHint")).toHaveText("Mevcut şifreyi korumak için boş bırakın.");
		await expect(page.locator(`${MODAL} .user-form-lockout`)).toContainText("tarihine kadar kilitli");
	});

	test("unused future lockouts do not leak into new users", async ({page}) => {
		const api = await openUsersPage(page);
		api.listRows = [createUser(8, {firstName: "Pippin", lastName: "Took", lockoutEnd: futureTime(1), accessFailedCount: 5})];
		await page.reload();
		await openEditModal(page, "Pippin Took");
		await page.locator(CANCEL_BUTTON).click();
		await openCreateModal(page);

		await expect(page.locator(`${MODAL} .user-form-lockout`)).toHaveCount(0);
		await expect(page.locator("#firstName")).toHaveValue("");
	});
});