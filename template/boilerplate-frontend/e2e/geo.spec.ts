import {test, expect, Page, Locator, WebSocketRoute} from "@playwright/test";
import {serveLocalizationDictionary} from "./localization-fixture";
import {ApiResponse, empty, EntityChangeAction, json, validationProblem} from "./api-fixture";

const RECORD_SEPARATOR = "\u001e";
const TIME = "2026-11-01T10:00:00Z";
const ROWS = ".data-table-tbody-row";
const ALL_GEO_PERMISSIONS = ["Country", "State", "City"].flatMap(entity => ["", ".Get", ".GetList", ".CreateOrUpdate", ".Delete"].map(action => `Geo.${entity}${action}`));
const READ_ONLY_GEO_PERMISSIONS = ["Country", "State", "City"].flatMap(entity => ["", ".Get", ".GetList"].map(action => `Geo.${entity}${action}`));

const COUNTRIES = [
	{id: 145, name: "Monaco", code: "MC"},
	{id: 226, name: "Turkey", code: "TR"}
];
const STATES = [
	{id: 3410, name: "Ankara", code: "06", countryId: 226},
	{id: 3480, name: "Istanbul", code: "34", countryId: 226}
];
const CITIES = [
	{id: 120001, name: "Cankaya", stateId: 3410, countryId: 226},
	{id: 133465, name: "Arnavutkoy", stateId: 3480, countryId: 226},
	{id: 145001, name: "Monaco", stateId: undefined, countryId: 145}
];

interface IGeoApiMock {
	socket?: WebSocketRoute;
	listUrls: {[entity: string]: URL[]};
	saveBodies: {[entity: string]: any[]};
	saveResponse?: ApiResponse;
	deleteUrls: string[];
	groupInvocations: string[];
	send(entity: string, change: object): void;
}


function auditors() {
	return {
		creator: {id: 1, fullName: "Admin User", auditedTime: TIME},
		lastModifier: {id: 2, fullName: "Mira Member", auditedTime: TIME},
		isCreatedByCurrentUser: false
	};
}

function countryView(country: any) {
	return {country, ...auditors()};
}

function stateView(state: any) {
	return {state, countryName: COUNTRIES.find(x => x.id === state.countryId)?.name, ...auditors()};
}

function cityView(city: any) {
	return {city, stateName: STATES.find(x => x.id === city.stateId)?.name, countryName: COUNTRIES.find(x => x.id === city.countryId)?.name, ...auditors()};
}

async function openGeoPage(page: Page, path: string, permissions: string[] = ALL_GEO_PERMISSIONS): Promise<IGeoApiMock> {
	const api: IGeoApiMock = {
		listUrls: {Country: [], State: [], City: []},
		saveBodies: {Country: [], State: [], City: []},
		deleteUrls: [],
		groupInvocations: [],
		send(entity: string, change: object): void {
			this.socket.send(JSON.stringify({type: 1, target: `EntityChange:${entity}`, arguments: [change]}) + RECORD_SEPARATOR);
		}
	};
	const views = {
		Country: () => COUNTRIES.map(countryView),
		State: (url: URL) => STATES.filter(x => !url.searchParams.get("CountryId") || x.countryId === Number(url.searchParams.get("CountryId"))).map(stateView),
		City: (url: URL) => CITIES.filter(x => (!url.searchParams.get("CountryId") || x.countryId === Number(url.searchParams.get("CountryId")))
			&& (!url.searchParams.get("StateId") || x.stateId === Number(url.searchParams.get("StateId")))).map(cityView)
	};
	const keys = {Country: "country", State: "state", City: "city"};

	await serveLocalizationDictionary(page);
	await page.route("**/hubs/notification/negotiate**", route => route.fulfill(json({
		negotiateVersion: 1, connectionId: "connection-1", connectionToken: "token-1", availableTransports: [{transport: "WebSockets", transferFormats: ["Text", "Binary"]}]
	})));
	await page.routeWebSocket(/hubs\/notification/, socket => {
		api.socket = socket;
		socket.onMessage(message => {
			for (const part of String(message).split(RECORD_SEPARATOR).filter(x => x)) {
				const invocation = JSON.parse(part);
				if (invocation.protocol) {
					socket.send("{}" + RECORD_SEPARATOR);
				} else if (invocation.type === 1) {
					api.groupInvocations.push(`${invocation.target}:${invocation.arguments[0]}`);
					socket.send(JSON.stringify({type: 3, invocationId: invocation.invocationId}) + RECORD_SEPARATOR);
				}
			}
		});
	});
	for (const entity of ["Country", "State", "City"]) {
		await page.route(`**/Geo/${entity}/GetList*`, route => {
			const url = new URL(route.request().url());
			api.listUrls[entity].push(url);
			const text = (url.searchParams.get("Text") ?? "").toLowerCase();
			const data = views[entity](url).filter((x: any) => x[keys[entity]].name.toLowerCase().includes(text));
			return route.fulfill(json({items: data, pagination: {pageNumber: 1, pageSize: 10, totalCount: data.length}}));
		});
		await page.route(`**/Geo/${entity}/Get/*`, route => {
			const id = Number(new URL(route.request().url()).pathname.split("/").pop());
			return route.fulfill(json(views[entity](new URL("http://localhost")).find((x: any) => x[keys[entity]].id === id)));
		});
		await page.route(`**/Geo/${entity}/CreateOrUpdate`, route => {
			api.saveBodies[entity].push(route.request().postDataJSON());
			return route.fulfill(api.saveResponse ?? json({id: 9}));
		});
		await page.route(`**/Geo/${entity}/Delete/*`, route => {
			api.deleteUrls.push(new URL(route.request().url()).pathname);
			return route.fulfill(empty());
		});
	}

	await page.addInitScript(granted => {
		sessionStorage.setItem("Boilerplate.AuthToken", JSON.stringify("token"));
		sessionStorage.setItem("Boilerplate.CurrentUserInformation", JSON.stringify({userId: 1, userName: "tester", permissions: granted}));
	}, permissions);
	await page.goto(path);
	await expect(page.locator(ROWS).first()).toBeVisible();
	return api;
}

function row(page: Page, text: string): Locator {
	return page.locator(ROWS, {hasText: text});
}

async function choose(scope: Locator, id: string, label: string): Promise<void> {
	await scope.locator(`#${id}`).click();
	await scope.locator(`.ui-select:has(#${id}) .ui-select-option`, {hasText: label}).first().click();
	await expect(scope.locator(`#${id}`)).toContainText(label);
}

function action(page: Page, text: string, name: string): Locator {
	return row(page, text).getByRole("button", {name});
}

test.describe("geo", () => {

	test("the menu lists the geo pages in their own section", async ({page}) => {
		await openGeoPage(page, "/Geo/Country");
		await page.locator(".floating-action-button").click();

		await expect(page.locator(".sidebar-section", {hasText: "Geography"})).toHaveAttribute("aria-expanded", "true");
		await expect(page.locator(".sidebar a[href='/Geo/Country']")).toHaveClass(/active/);
		await expect(page.locator(".sidebar a[href='/Geo/State']")).toBeVisible();
		await expect(page.locator(".sidebar a[href='/Geo/City']")).toBeVisible();
	});

	test("the countries are listed by name with their codes and can be searched", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/Country");

		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "Code", "Last Modification", "Actions"]);
		await expect(row(page, "Turkey").locator("td").nth(1)).toHaveText("TR");
		expect(api.listUrls.Country[0].searchParams.get("SortBy")).toBe("Name asc");

		await page.locator("#searchText").fill("tur");
		await expect(page.locator(ROWS)).toHaveCount(1);
		expect(api.listUrls.Country.at(-1).searchParams.get("Text")).toBe("tur");
	});

	test("a country is created, a taken code is shown in the form and a country is edited", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/Country");

		await page.getByRole("button", {name: "Create"}).click();
		await page.locator(".modal #name").fill("Narnia");
		await page.locator(".modal #code").fill("NA");
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();
		await expect(page.locator(".toast", {hasText: "'Narnia' is saved successfully."})).toBeVisible();
		expect(api.saveBodies.Country[0]).toEqual({name: "Narnia", code: "NA"});

		api.saveResponse = validationProblem({Code: ["Another country already uses this code!"]});
		await action(page, "Monaco", "Edit").click();
		await expect(page.locator(".modal #name")).toHaveValue("Monaco");
		await page.locator(".modal #code").fill("TR");
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();
		await expect(page.locator(".modal .col-12, .modal .mb-3").filter({has: page.locator("#code")}).locator("app-validation-message")).toContainText("Another country already uses this code!");
		expect(api.saveBodies.Country[1]).toEqual({id: 145, name: "Monaco", code: "TR"});
	});

	test("deleting a country warns that its states and cities are deleted too", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/Country");

		await action(page, "Turkey", "Delete").click();
		await expect(page.locator(".modal")).toContainText("'Turkey' will be deleted together with its states and cities.");
		await page.locator(".modal").getByRole("button", {name: "Delete"}).click();

		await expect(page.locator(".toast", {hasText: "'Turkey' is deleted successfully."})).toBeVisible();
		expect(api.deleteUrls).toEqual(["/Geo/Country/Delete/226"]);
	});

	test("the details of a country show its code and auditors", async ({page}) => {
		await openGeoPage(page, "/Geo/Country");

		await action(page, "Turkey", "Details").click();

		await expect(page.locator(".modal h3")).toHaveText("Turkey");
		await expect(page.locator(".modal dl")).toContainText("TR");
		await expect(page.locator(".modal dl")).toContainText("Admin User");
		await expect(page.locator(".modal dl .app-avatar-initials").first()).toHaveAttribute("data-initials", "AU");
	});

	test("the states are filtered by their country and a new state starts in that country", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/State");

		await expect(page.locator(".data-table-thead-row-header")).toHaveText(["Name", "Code", "Country", "Last Modification", "Actions"]);
		await choose(page.locator("body"), "countryFilter", "Turkey");
		await expect.poll(() => api.listUrls.State.at(-1).searchParams.get("CountryId")).toBe("226");
		await expect(page.locator(ROWS)).toHaveCount(2);

		await page.locator("app-select").filter({has: page.locator("#countryFilter")}).getByRole("button", {name: "Clear"}).click();
		await expect.poll(() => api.listUrls.State.at(-1).searchParams.has("CountryId")).toBe(false);
		await choose(page.locator("body"), "countryFilter", "Turkey");
		await expect.poll(() => api.listUrls.State.at(-1).searchParams.get("CountryId")).toBe("226");

		await page.getByRole("button", {name: "Create"}).click();
		await expect(page.locator(".modal #countryId")).toContainText("Turkey");
		await page.locator(".modal #name").fill("Thrace");
		await page.locator(".modal").getByRole("button", {name: "Save"}).click();
		await expect.poll(() => api.saveBodies.State.length).toBe(1);
		expect(api.saveBodies.State[0]).toEqual({name: "Thrace", countryId: 226});
	});

	test("deleting a state warns that its cities are deleted too", async ({page}) => {
		await openGeoPage(page, "/Geo/State");

		await action(page, "Ankara", "Delete").click();

		await expect(page.locator(".modal")).toContainText("'Ankara' will be deleted together with its cities.");
	});

	test("the cities are filtered by their country and state and the state waits for the country", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/City");
		await expect(page.locator("#stateFilter")).toBeDisabled();

		await choose(page.locator("body"), "countryFilter", "Turkey");
		await expect(page.locator("#stateFilter")).toBeEnabled();
		await choose(page.locator("body"), "stateFilter", "Istanbul");

		await expect.poll(() => api.listUrls.City.at(-1).searchParams.get("StateId")).toBe("3480");
		expect(api.listUrls.City.at(-1).searchParams.get("CountryId")).toBe("226");
		await expect(page.locator(ROWS)).toHaveCount(1);
		await expect(row(page, "Arnavutkoy").locator("td").nth(1)).toHaveText("Istanbul");

		await page.locator("button.btn-danger", {hasText: "Clear"}).click();
		await expect(page.locator("#countryFilter")).toContainText("Country");
		await expect(page.locator(ROWS)).toHaveCount(3);
		await expect(row(page, "Monaco").locator("td").nth(1)).toHaveText("-");
	});

	test("a city is saved with an optional state of the selected country", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/City");

		await page.getByRole("button", {name: "Create"}).click();
		const modal = page.locator(".modal");
		await expect(modal.locator("#stateId")).toBeDisabled();
		await modal.locator("#name").fill("Kemerburgaz");
		await choose(modal, "countryId", "Turkey");
		await choose(modal, "stateId", "Istanbul");
		await choose(modal, "countryId", "Monaco");
		await expect(modal.locator("#stateId")).toBeDisabled();
		await choose(modal, "countryId", "Turkey");
		await choose(modal, "stateId", "Istanbul");
		await modal.getByRole("button", {name: "Save"}).click();

		await expect.poll(() => api.saveBodies.City.length).toBe(1);
		expect(api.saveBodies.City[0]).toEqual({name: "Kemerburgaz", countryId: 226, stateId: 3480});
	});

	test("editing a city keeps its state and country", async ({page}) => {
		await openGeoPage(page, "/Geo/City");

		await action(page, "Arnavutkoy", "Edit").click();

		await expect(page.locator(".modal #name")).toHaveValue("Arnavutkoy");
		await expect(page.locator(".modal #countryId")).toContainText("Turkey");
		await expect(page.locator(".modal #stateId")).toContainText("Istanbul");
	});

	test("a change of a city or of its country refreshes the city list", async ({page}) => {
		const api = await openGeoPage(page, "/Geo/City");
		await expect.poll(() => api.groupInvocations).toEqual(expect.arrayContaining(["JoinGroup:Entity:City", "JoinGroup:Entity:State", "JoinGroup:Entity:Country"]));
		const requests = api.listUrls.City.length;

		api.send("City", {action: EntityChangeAction.Updated, entityId: 133465});
		await expect.poll(() => api.listUrls.City.length).toBe(requests + 1);

		api.send("Country", {action: EntityChangeAction.Updated, entityId: 226});
		await expect.poll(() => api.listUrls.City.length).toBe(requests + 2);
	});

	test("the read only permissions show the lists and the details without changing them", async ({page}) => {
		await openGeoPage(page, "/Geo/City", READ_ONLY_GEO_PERMISSIONS);

		await expect(page.getByRole("button", {name: "Create"})).toHaveCount(0);
		await expect(row(page, "Arnavutkoy").getByRole("button")).toHaveCount(1);
		await expect(action(page, "Arnavutkoy", "Details")).toBeVisible();
	});

	for (const colorScheme of ["light", "dark"] as const) {
		for (const viewport of [{name: "desktop", width: 1440, height: 900}, {name: "phone", width: 375, height: 740}]) {
			test(`the city page and its form fit the ${colorScheme} theme on a ${viewport.name} without browser warnings`, async ({page}) => {
				const problems: string[] = [];
				page.on("console", message => {
					if (message.type() === "warning" || message.type() === "error") {
						problems.push(message.text());
					}
				});
				await page.emulateMedia({colorScheme});
				await page.setViewportSize(viewport);
				await openGeoPage(page, "/Geo/City");
				await choose(page.locator("body"), "countryFilter", "Turkey");
				await page.waitForTimeout(400);

				const scrollWidth = await page.evaluate(() => document.documentElement.scrollWidth);
				expect(scrollWidth).toBeLessThanOrEqual(viewport.width);
				for (const id of ["#searchText", "#countryFilter", "#stateFilter"]) {
					const box = await page.locator(id).boundingBox();
					expect(box.x + box.width).toBeLessThanOrEqual(viewport.width);
				}

				await page.screenshot({path: `e2e/screenshots/geo-city-${colorScheme}-${viewport.name}.png`, fullPage: true});
				await page.getByRole("button", {name: "Create"}).click();
				await page.waitForTimeout(400);
				await page.screenshot({path: `e2e/screenshots/geo-city-form-${colorScheme}-${viewport.name}.png`});
				expect(problems).toEqual([]);
			});
		}
	}
});