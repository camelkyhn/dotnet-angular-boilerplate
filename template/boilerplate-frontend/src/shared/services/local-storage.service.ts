import {Injectable} from "@angular/core";

@Injectable({
	providedIn: "root"
})
export class LocalStorageService {

	public setItem(key: string, data: any): void {
		localStorage.setItem(key, JSON.stringify(data));
	}

	public getItem<T>(key: string): T {
		return JSON.parse(localStorage.getItem(key)) as T;
	}

	public removeItem(key: string): void {
		localStorage.removeItem(key);
	}
}