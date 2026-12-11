import {DestroyRef, Inject, Injectable, signal} from "@angular/core";
import {DOCUMENT} from "@angular/common";
import {AppConsts} from "@shared/constants/AppConsts";
import {LocalStorageService} from "@shared/services/local-storage.service";

export type Theme = "light" | "dark";

@Injectable({
	providedIn: "root"
})
export class ThemeService {

	private static readonly ThemeAttribute = "data-bs-theme";
	private static readonly DarkSchemeQuery = "(prefers-color-scheme: dark)";
	private static readonly ReducedMotionQuery = "(prefers-reduced-motion: reduce)";

	private readonly _theme = signal<Theme>("light");
	private readonly _darkSchemeQuery: MediaQueryList;

	readonly theme = this._theme.asReadonly();

	constructor(
		private readonly _localStorageService: LocalStorageService,
		@Inject(DOCUMENT) private readonly _document: Document,
		destroyRef: DestroyRef
	) {
		this._darkSchemeQuery = this._document.defaultView.matchMedia(ThemeService.DarkSchemeQuery);
		const onSystemThemeChange = () => {
			if (this.getSavedTheme() === null) {
				this.applyWithTransition(this.getSystemTheme());
			}
		};
		this._darkSchemeQuery.addEventListener("change", onSystemThemeChange);
		destroyRef.onDestroy(() => this._darkSchemeQuery.removeEventListener("change", onSystemThemeChange));
		this.apply(this.getSavedTheme() ?? this.getSystemTheme());
	}

	isDark(): boolean {
		return this._theme() === "dark";
	}

	toggle(): void {
		const theme: Theme = this.isDark() ? "light" : "dark";
		this._localStorageService.setItem(AppConsts.ThemeKey, theme);
		this.applyWithTransition(theme);
	}

	private applyWithTransition(theme: Theme): void {
		if (theme === this._theme()) {
			return;
		}

		this._theme.set(theme);
		if (typeof this._document.startViewTransition !== "function" || this._document.defaultView.matchMedia(ThemeService.ReducedMotionQuery).matches) {
			this.applyAttribute(theme);
			return;
		}

		const transition = this._document.startViewTransition(() => this.applyAttribute(this._theme()));
		transition.ready.catch(() => this.applyAttribute(this._theme()));
	}

	private apply(theme: Theme): void {
		this._theme.set(theme);
		this.applyAttribute(theme);
	}

	private applyAttribute(theme: Theme): void {
		this._document.documentElement.setAttribute(ThemeService.ThemeAttribute, theme);
	}

	private getSavedTheme(): Theme | null {
		try {
			const theme = this._localStorageService.getItem<string>(AppConsts.ThemeKey);
			return theme === "light" || theme === "dark" ? theme : null;
		} catch {
			return null;
		}
	}

	private getSystemTheme(): Theme {
		return this._darkSchemeQuery.matches ? "dark" : "light";
	}
}
