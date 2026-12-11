import {test, expect, Page, Locator} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, json, validationProblem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const IMAGE_ID = "01968a5c-0000-7000-8000-000000000001";
// #if GEO
const PROFILE_PERMISSIONS = ["Identity.Account", "Identity.Account.GetProfile", "Identity.Account.UpdateProfile", "Identity.Account.UpdateUserImage", "Identity.Account.DeleteUserImage", "Geo.Country.GetList", "Geo.State.GetList", "Geo.City.GetList"];
// #else
const PROFILE_PERMISSIONS = ["Identity.Account", "Identity.Account.GetProfile", "Identity.Account.UpdateProfile", "Identity.Account.UpdateUserImage", "Identity.Account.DeleteUserImage"];
// #endif

// #if GEO
const COUNTRIES = [
	{id: 145, name: "Monaco", code: "MC"},
	{id: 226, name: "Turkey", code: "TR"}
];
const STATES = [
	{id: 3480, name: "Istanbul", countryId: 226},
	{id: 3410, name: "Ankara", countryId: 226}
];
const CITIES = [
	{id: 133465, name: "Arnavutkoy", stateId: 3480, countryId: 226},
	{id: 133470, name: "Kadikoy", stateId: 3480, countryId: 226},
	{id: 120001, name: "Cankaya", stateId: 3410, countryId: 226},
	{id: 145001, name: "Monaco", stateId: undefined, countryId: 145}
];

// #endif
interface IProfileApiMock {
	profile: any;
	updateBodies: any[];
	updateResponse?: ApiResponse;
	imageForms: {[key: string]: string}[];
	imageResponse?: ApiResponse;
	deleteCount: number;
	// #if GEO
	cityUrls: URL[];
	stateUrls: URL[];
	// #endif
}


// #if GEO
function createProfile(options: {imageFileRecordId?: string, address?: object | null} = {}) {
	return {
		id: 2,
		firstName: "Mira",
		lastName: "Member",
		fullName: "Mira Member",
		userName: "mira",
		email: "mira@boilerplate.test",
		imageFileRecordId: options.imageFileRecordId,
		address: options.address === undefined
			? {address: {id: 40, firstLine: "Hero Street 1", secondLine: null, postalCode: "34275", cityId: 133465}, cityName: "Arnavutkoy", stateId: 3480, stateName: "Istanbul", countryId: 226, countryName: "Turkey"}
			: options.address
	};
}
// #else
function createProfile(options: {imageFileRecordId?: string} = {}) {
	return {
		id: 2,
		firstName: "Mira",
		lastName: "Member",
		fullName: "Mira Member",
		userName: "mira",
		email: "mira@boilerplate.test",
		imageFileRecordId: options.imageFileRecordId
	};
}
// #endif

function parseMultipart(body: string): {[key: string]: string} {
	const fields: {[key: string]: string} = {};
	for (const match of body.matchAll(/name="([^"]+)"(?:; filename="([^"]+)")?\r\n(?:Content-Type: [^\r\n]+\r\n)?\r\n([\s\S]*?)\r\n--/g)) {
		fields[match[1]] = match[2] ?? match[3];
	}

	return fields;
}

async function createImage(page: Page, width: number, height: number): Promise<Buffer> {
	const base64 = await page.evaluate(([w, h]) => {
		const canvas = document.createElement("canvas");
		canvas.width = w;
		canvas.height = h;
		const context = canvas.getContext("2d");
		context.fillStyle = "#c0392b";
		context.fillRect(0, 0, w / 2, h);
		context.fillStyle = "#2980b9";
		context.fillRect(w / 2, 0, w / 2, h);
		return canvas.toDataURL("image/png").split(",")[1];
	}, [width, height]);
	return Buffer.from(base64, "base64");
}

async function openProfilePage(page: Page, profile: any = createProfile(), permissions: string[] = PROFILE_PERMISSIONS): Promise<IProfileApiMock> {
	// #if GEO
	const api: IProfileApiMock = {profile, updateBodies: [], imageForms: [], deleteCount: 0, cityUrls: [], stateUrls: []};
	// #else
	const api: IProfileApiMock = {profile, updateBodies: [], imageForms: [], deleteCount: 0};
	// #endif
	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		socket.onMessage(message => {
			if (String(message).includes("protocol")) {
				socket.send("{}" + RECORD_SEPARATOR);
			}
		});
	});
	await page.route("**/Identity/Account/GetProfile*", route => route.fulfill(json(api.profile)));
	await page.route("**/Identity/Account/UpdateProfile", route => {
		const body = route.request().postDataJSON();
		api.updateBodies.push(body);
		if (api.updateResponse) {
			return route.fulfill(api.updateResponse);
		}

		// #if GEO
		const city = CITIES.find(x => x.id === body.address?.cityId);
		const state = STATES.find(x => x.id === city?.stateId);
		const country = COUNTRIES.find(x => x.id === city?.countryId);
		api.profile = {
			...api.profile, firstName: body.firstName, lastName: body.lastName, fullName: `${body.firstName} ${body.lastName}`,
			address: body.address ? {address: {...body.address, id: body.address.id ?? 41}, cityName: city.name, stateId: state?.id, stateName: state?.name, countryId: country.id, countryName: country.name} : null
		};
		// #else
		api.profile = {...api.profile, firstName: body.firstName, lastName: body.lastName, fullName: `${body.firstName} ${body.lastName}`};
		// #endif
		return route.fulfill(json(api.profile));
	});
	await page.route("**/Identity/Account/UpdateUserImage", route => {
		api.imageForms.push(parseMultipart(route.request().postDataBuffer().toString("latin1")));
		api.profile = {...api.profile, imageFileRecordId: IMAGE_ID};
		return route.fulfill(api.imageResponse ?? json(api.profile));
	});
	await page.route("**/Identity/Account/DeleteUserImage", route => {
		api.deleteCount++;
		api.profile = {...api.profile, imageFileRecordId: undefined};
		return route.fulfill(json(api.profile));
	});
	// #if GEO
	await page.route("**/Geo/Country/GetList*", route => route.fulfill(json({items: COUNTRIES.map(country => ({country}))})));
	await page.route("**/Geo/State/GetList*", route => {
		const url = new URL(route.request().url());
		api.stateUrls.push(url);
		const countryId = Number(url.searchParams.get("CountryId"));
		return route.fulfill(json({items: STATES.filter(x => x.countryId === countryId).map(state => ({state}))}));
	});
	await page.route("**/Geo/City/GetList*", route => {
		const url = new URL(route.request().url());
		api.cityUrls.push(url);
		const text = (url.searchParams.get("Text") ?? "").toLowerCase();
		const countryId = Number(url.searchParams.get("CountryId"));
		const stateId = url.searchParams.get("StateId");
		const cities = CITIES.filter(x => x.countryId === countryId && (!stateId || x.stateId === Number(stateId)) && x.name.toLowerCase().includes(text));
		return route.fulfill(json({items: cities.map(city => ({city}))}));
	});
	// #endif
	await page.route("**/System/FileRecord/Get/*", async route => {
		const image = await createImage(page, 8, 8);
		await route.fulfill({status: 200, contentType: "image/png", body: image});
	});
	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 2, userName: "mira", userEmail: "mira@boilerplate.test", permissions: granted}));
	}, permissions);
	await page.goto("/Home/Profile");
	await expect(page.locator("#firstName")).toHaveValue(profile.firstName);
	return api;
}

// #if GEO
function select(page: Page, id: string): Locator {
	return page.locator(`.ui-select:has(#${id})`);
}

async function choose(page: Page, id: string, label: string, search?: string): Promise<void> {
	await page.locator(`#${id}`).click();
	if (search !== undefined) {
		await select(page, id).locator(".ui-select-search-input").fill(search);
	}

	await select(page, id).locator(".ui-select-option", {hasText: label}).first().click();
	await expect(page.locator(`#${id}`)).toContainText(label);
}

// #endif
async function uploadImage(page: Page, width: number = 400, height: number = 200): Promise<void> {
	const image = await createImage(page, width, height);
	await page.getByTestId("profile-image-input").setInputFiles({name: "mira.png", mimeType: "image/png", buffer: image});
	await expect(page.locator(".image-crop-image")).toBeVisible();
}

function contrastOf(element: Locator): Promise<number> {
	return element.evaluate(node => {
		const parse = (color: string) => color.match(/[\d.]+/g).map(Number);
		const luminance = (rgb: number[]) => {
			const [r, g, b] = rgb.map(x => x / 255).map(x => x <= 0.03928 ? x / 12.92 : Math.pow((x + 0.055) / 1.055, 2.4));
			return 0.2126 * r + 0.7152 * g + 0.0722 * b;
		};
		let background = [255, 255, 255];
		for (let current: Element = node; current; current = current.parentElement) {
			const [r, g, b, alpha = 1] = parse(getComputedStyle(current).backgroundColor);
			if (alpha > 0) {
				background = [r, g, b];
				break;
			}
		}

		const [r, g, b, alpha = 1] = parse(getComputedStyle(node).color);
		const foreground = [r, g, b].map((value, index) => value * alpha + background[index] * (1 - alpha));
		const lighter = Math.max(luminance(foreground), luminance(background));
		const darker = Math.min(luminance(foreground), luminance(background));
		return (lighter + 0.05) / (darker + 0.05);
	});
}

test.describe("profile", () => {

	test("the menu offers the profile page only with its permission", async ({page}) => {
		await openProfilePage(page);
		await page.locator(".floating-action-button").click();

		await expect(page.locator(".sidebar a[href='/Home/Profile']")).toHaveClass(/active/);
	});

	// #if GEO
	test("the profile is shown with its address and the initials when there is no picture", async ({page}) => {
		await openProfilePage(page);

		await expect(page.locator("#lastName")).toHaveValue("Member");
		await expect(page.getByTestId("profile-image")).toContainText("mira@boilerplate.test");
		await expect(page.getByTestId("profile-image").locator(".app-avatar-initials")).toHaveAttribute("data-initials", "MM");
		await expect(page.locator("#countryId")).toContainText("Turkey");
		await expect(page.locator("#stateId")).toContainText("Istanbul");
		await expect(page.locator("#cityId")).toContainText("Arnavutkoy");
		await expect(page.locator("#firstLine")).toHaveValue("Hero Street 1");
		await expect(page.locator("#postalCode")).toHaveValue("34275");
		await expect(page.getByRole("button", {name: "Remove picture"})).toHaveCount(0);
	});
	// #else
	test("the profile is shown with the initials when there is no picture", async ({page}) => {
		await openProfilePage(page);

		await expect(page.locator("#lastName")).toHaveValue("Member");
		await expect(page.getByTestId("profile-image")).toContainText("mira@boilerplate.test");
		await expect(page.getByTestId("profile-image").locator(".app-avatar-initials")).toHaveAttribute("data-initials", "MM");
		await expect(page.getByRole("button", {name: "Remove picture"})).toHaveCount(0);
	});
	// #endif

	// #if GEO
	test("saving sends the names and the address and refreshes the user card", async ({page}) => {
		const api = await openProfilePage(page);

		await page.locator("#firstName").fill("Mirabel");
		await choose(page, "cityId", "Kadikoy", "kadi");
		await page.locator("#secondLine").fill("Floor 3");
		await page.getByRole("button", {name: "Save"}).click();

		await expect(page.locator(".toast", {hasText: "Your profile is saved."})).toBeVisible();
		expect(api.updateBodies).toEqual([{firstName: "Mirabel", lastName: "Member", address: {id: 40, firstLine: "Hero Street 1", secondLine: "Floor 3", postalCode: "34275", cityId: 133470}}]);
		await page.locator(".floating-action-button").click();
		await expect(page.locator(".user-card")).toContainText("Mirabel Member");
	});
	// #else
	test("saving sends the names and refreshes the user card", async ({page}) => {
		const api = await openProfilePage(page);

		await page.locator("#firstName").fill("Mirabel");
		await page.getByRole("button", {name: "Save"}).click();

		await expect(page.locator(".toast", {hasText: "Your profile is saved."})).toBeVisible();
		expect(api.updateBodies).toEqual([{firstName: "Mirabel", lastName: "Member"}]);
		await page.locator(".floating-action-button").click();
		await expect(page.locator(".user-card")).toContainText("Mirabel Member");
	});
	// #endif

	// #if GEO
	test("the city search asks the server with the text, the country and the state", async ({page}) => {
		const api = await openProfilePage(page);

		await page.locator("#cityId").click();
		await select(page, "cityId").locator(".ui-select-search-input").fill("arn");

		await expect.poll(() => api.cityUrls.some(x => x.searchParams.get("Text") === "arn")).toBe(true);
		const url = api.cityUrls.find(x => x.searchParams.get("Text") === "arn");
		expect(url.searchParams.get("Text")).toBe("arn");
		expect(url.searchParams.get("CountryId")).toBe("226");
		expect(url.searchParams.get("StateId")).toBe("3480");
		expect(url.searchParams.get("SortBy")).toBe("Name asc");
	});

	test("changing the country clears the state and the city and loads the states of the new country", async ({page}) => {
		const api = await openProfilePage(page);

		await choose(page, "countryId", "Monaco", "mon");

		await expect(page.locator("#stateId")).toBeDisabled();
		await expect(page.locator("#cityId")).toBeEnabled();
		await expect(page.locator("#cityId")).toContainText("Select...");
		expect(api.stateUrls.at(-1).searchParams.get("CountryId")).toBe("145");
		await expect(page.getByRole("button", {name: "Save"})).toBeDisabled();

		await choose(page, "cityId", "Monaco");
		await expect(page.getByRole("button", {name: "Save"})).toBeEnabled();
	});

	test("the city waits for a state in a country with states", async ({page}) => {
		await openProfilePage(page, createProfile({address: null}));

		await expect(page.locator("#stateId")).toBeDisabled();
		await expect(page.locator("#cityId")).toBeDisabled();
		await expect(page.locator("#cityId")).toContainText("Select a country first");

		await choose(page, "countryId", "Turkey", "tur");
		await expect(page.locator("#cityId")).toContainText("Select a state first");
		await expect(page.locator("#cityId")).toBeDisabled();

		await choose(page, "stateId", "Ankara");
		await expect(page.locator("#cityId")).toBeEnabled();
	});

	test("a partly filled address needs the country, the city and the street", async ({page}) => {
		await openProfilePage(page, createProfile({address: null}));
		const save = page.getByRole("button", {name: "Save"});
		await expect(save).toBeEnabled();

		await page.locator("#postalCode").fill("06100");
		await expect(save).toBeDisabled();

		await page.locator("#postalCode").fill("");
		await expect(save).toBeEnabled();
	});

	test("clearing the address saves the profile without an address", async ({page}) => {
		const api = await openProfilePage(page);

		await page.getByRole("button", {name: "Clear address"}).click();
		await expect(page.locator("#firstLine")).toHaveValue("");
		await expect(page.locator("#countryId")).toContainText("Select...");
		await page.getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.updateBodies.length).toBe(1);
		expect(api.updateBodies[0].address).toBeUndefined();
		await expect(page.getByRole("button", {name: "Clear address"})).toHaveCount(0);
	});

	test("a server error of the city is shown under the city", async ({page}) => {
		const api = await openProfilePage(page);
		api.updateResponse = validationProblem({"Address.CityId": ["Select a valid city."]});

		await page.getByRole("button", {name: "Save"}).click();

		await expect(page.locator(".col-12:has(#cityId) app-validation-message")).toContainText("Select a valid city.");
	});

	// #endif
	test("a picture is cropped in a dialog and uploaded with the selected square", async ({page}) => {
		const api = await openProfilePage(page);

		await uploadImage(page, 400, 200);
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();

		await expect(page.locator(".toast", {hasText: "Your picture is saved."})).toBeVisible();
		expect(api.imageForms).toEqual([{File: "mira.png", X: "100", Y: "0", Size: "200"}]);
		await expect(page.getByTestId("profile-image").locator("img.app-avatar-image")).toHaveAttribute("src", new RegExp(`/System/FileRecord/Get/${IMAGE_ID}$`));
		await expect(page.getByRole("button", {name: "Change picture"})).toBeVisible();
		await page.locator(".floating-action-button").click();
		await expect(page.locator(".user-card img.app-avatar-image")).toBeVisible();
	});

	test("the crop area follows the keyboard and the zoom", async ({page}) => {
		const api = await openProfilePage(page);

		await uploadImage(page, 400, 200);
		await page.locator(".image-crop-viewport").focus();
		for (let index = 0; index < 10; index++) {
			await page.keyboard.press("+");
		}

		await page.keyboard.press("ArrowRight");
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.imageForms.length).toBe(1);
		expect(api.imageForms[0]).toEqual({File: "mira.png", X: "153", Y: "50", Size: "100"});
	});

	test("dragging the picture moves the crop area but never outside the picture", async ({page}) => {
		const api = await openProfilePage(page);

		await uploadImage(page, 400, 200);
		const box = await page.locator(".image-crop-viewport").boundingBox();
		await page.mouse.move(box.x + box.width / 2, box.y + box.height / 2);
		await page.mouse.down();
		await page.mouse.move(box.x + box.width * 2, box.y - box.height, {steps: 8});
		await page.mouse.up();
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.imageForms.length).toBe(1);
		expect(api.imageForms[0]).toEqual({File: "mira.png", X: "0", Y: "0", Size: "200"});
	});

	test("cancelling the crop uploads nothing", async ({page}) => {
		const api = await openProfilePage(page);

		await uploadImage(page);
		await page.locator(".modal").getByRole("button", {name: "Cancel"}).click();

		await expect(page.locator(".modal")).toHaveCount(0);
		expect(api.imageForms).toEqual([]);
	});

	test("a file which is not an allowed picture or is too large is rejected before cropping", async ({page}) => {
		const api = await openProfilePage(page);

		await page.getByTestId("profile-image-input").setInputFiles({name: "notes.gif", mimeType: "image/gif", buffer: Buffer.from("GIF89a")});
		await expect(page.locator(".toast", {hasText: "Upload a JPEG, PNG or WebP image."})).toBeVisible();

		await page.getByTestId("profile-image-input").setInputFiles({name: "large.png", mimeType: "image/png", buffer: Buffer.alloc(5 * 1024 * 1024 + 1)});
		await expect(page.locator(".toast", {hasText: "The image must not be larger than 5 MB."})).toBeVisible();
		await expect(page.locator(".modal")).toHaveCount(0);
		expect(api.imageForms).toEqual([]);
	});

	test("the picture is removed after the confirmation", async ({page}) => {
		const api = await openProfilePage(page, createProfile({imageFileRecordId: IMAGE_ID}));
		await expect(page.getByTestId("profile-image").locator("img.app-avatar-image")).toBeVisible();

		await page.getByRole("button", {name: "Remove picture"}).click();
		await page.locator(".modal").getByRole("button", {name: "No"}).click();
		expect(api.deleteCount).toBe(0);

		await page.getByRole("button", {name: "Remove picture"}).click();
		await page.locator(".modal").getByRole("button", {name: "Yes"}).click();

		await expect(page.locator(".toast", {hasText: "Your picture is removed."})).toBeVisible();
		expect(api.deleteCount).toBe(1);
		await expect(page.getByTestId("profile-image").locator(".app-avatar-initials")).toBeVisible();
		await expect(page.getByRole("button", {name: "Remove picture"})).toHaveCount(0);
	});

	test("a broken picture falls back to the initials", async ({page}) => {
		await openProfilePage(page, createProfile({imageFileRecordId: IMAGE_ID}));
		await page.route("**/System/FileRecord/Get/*", route => route.fulfill({status: 404}));
		await page.reload();

		await expect(page.getByTestId("profile-image").locator(".app-avatar-initials")).toHaveAttribute("data-initials", "MM");
	});

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
			test(`the page and the crop dialog are readable in the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const problems: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						problems.push(message.text());
					}
				});
				await page.emulateMedia({colorScheme});
				await page.setViewportSize(viewport);
				await openProfilePage(page, createProfile({imageFileRecordId: IMAGE_ID}));
				await expect(page.getByRole("button", {name: "Remove picture"})).toBeVisible();
				await page.waitForTimeout(400);

				// #if GEO
				for (const element of [page.locator("h3"), page.getByTestId("profile-image").locator(".text-body-secondary").first(), page.getByRole("button", {name: "Change picture"}), page.getByRole("button", {name: "Remove picture"}), page.getByRole("button", {name: "Clear address"}), page.locator(".form-text").last(), page.locator("label[for=secondLine] span")]) {
				// #else
				for (const element of [page.locator("h3"), page.getByTestId("profile-image").locator(".text-body-secondary").first(), page.getByRole("button", {name: "Change picture"}), page.getByRole("button", {name: "Remove picture"})]) {
				// #endif
					const contrast = await contrastOf(element);
					const classNameAndColor = await element.evaluate(node => node.className + " | " + getComputedStyle(node).color);
					expect(contrast, classNameAndColor).toBeGreaterThanOrEqual(4.5);
				}

				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);
				await page.screenshot({path: `e2e/screenshots/profile-${colorScheme}-${viewport.name}.png`, fullPage: true});

				await uploadImage(page);
				await page.waitForTimeout(400);
				const cropBox = await page.locator(".image-crop-viewport").boundingBox();
				expect(cropBox.x).toBeGreaterThanOrEqual(0);
				expect(cropBox.x + cropBox.width).toBeLessThanOrEqual(viewport.width);
				expect(Math.round(cropBox.width)).toBe(Math.round(cropBox.height));
				await page.screenshot({path: `e2e/screenshots/profile-crop-${colorScheme}-${viewport.name}.png`});
				expect(problems).toEqual([]);
			});
		}
	}
});