import {Injectable} from "@angular/core";

@Injectable({
	providedIn: "root"
})
export class SessionStorageService {

	public setItem(key: string, data: any): void {
		sessionStorage.setItem(key, JSON.stringify(data));
	}

	public getItem<T>(key: string): T {
		return JSON.parse(sessionStorage.getItem(key)) as T;
	}

	public removeItem(key: string): void {
		sessionStorage.removeItem(key);
	}
}