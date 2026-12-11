import {describe, expect, it} from "vitest";
import {orderBy, orderByDescending} from "@shared/helpers/ArrayHelper";

describe("ArrayHelper", () => {
	const items = [{name: "beta", rank: 2}, {name: "Alpha", rank: 10}, {name: "gamma", rank: 1}];

	it("orders texts by the current locale without changing the source", () => {
		const ordered = orderBy(items, x => x.name);

		expect(ordered.map(x => x.name)).toEqual(["Alpha", "beta", "gamma"]);
		expect(items.map(x => x.name)).toEqual(["beta", "Alpha", "gamma"]);
	});

	it("orders numbers by value", () => {
		expect(orderBy(items, x => x.rank).map(x => x.rank)).toEqual([1, 2, 10]);
	});

	it("orders in descending order", () => {
		expect(orderByDescending(items, x => x.rank).map(x => x.rank)).toEqual([10, 2, 1]);
		expect(orderByDescending(items, x => x.name).map(x => x.name)).toEqual(["gamma", "beta", "Alpha"]);
	});
});