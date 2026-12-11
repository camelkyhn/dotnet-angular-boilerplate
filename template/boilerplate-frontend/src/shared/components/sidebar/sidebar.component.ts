import {Component, Injector, ChangeDetectionStrategy} from "@angular/core";
import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
import {isActive, IsActiveMatchOptions, NavigationEnd, Router} from "@angular/router";
import {filter} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountService} from "@shared/services/account.service";
import {CurrentProfileService} from "@shared/services/current-profile.service";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {LocalStorageService} from "@shared/services/local-storage.service";
import {CurrentUserInformation} from "@shared/models/auth/CurrentUserInformation";
import {IMenuItem} from "@shared/models/ui/MenuModels";
import * as oh from "@shared/helpers/ObjectHelper";
import * as sh from "@shared/helpers/StringHelper";
import {UrlConsts} from "@shared/constants/UrlConsts";
import {AppConsts} from "@shared/constants/AppConsts";
import {Menu} from "@shared/components/sidebar/menu";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

@Component({
	selector: "app-sidebar",
	templateUrl: "./sidebar.component.html",
	styleUrl: "./sidebar.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class SidebarComponent extends AppComponentBase {

	private static readonly ActiveRouteMatchOptions: IsActiveMatchOptions = {paths: "subset", queryParams: "ignored", fragment: "ignored", matrixParams: "ignored"};

	readonly menuItems: IMenuItem[] = Menu.Items;

	private _expandedSectionNames: string[];

	constructor(
		injector: Injector,
		private readonly _accountService: AccountService,
		private readonly _currentProfileService: CurrentProfileService,
		private readonly _applicationVariableService: ApplicationVariableService,
		private readonly _localStorageService: LocalStorageService,
		private readonly _router: Router
	) {
		super(injector);
		this._expandedSectionNames = this._localStorageService.getItem<string[]>(AppConsts.MenuExpandedSectionsKey) ?? [];
		this._router.events.pipe(filter(event => event instanceof NavigationEnd), takeUntilDestroyed()).subscribe(() => this.expandActiveSections(this.menuItems));
	}

	get isAuthenticated(): boolean {
		return this._accountService.isAuthenticated();
	}

	get currentUser(): CurrentUserInformation {
		return this._accountService.getCurrentUserInformation();
	}

	get profileImageUrl(): string | undefined {
		return getFileRecordUrl(this._currentProfileService.profile()?.imageFileRecordId);
	}

	get displayName(): string {
		const user = this.currentUser;
		if (oh.isNil(user)) {
			return "";
		}

		return this._currentProfileService.profile()?.fullName || user.userName || user.userEmail;
	}

	getVisibleItems(items: IMenuItem[]): IMenuItem[] {
		return items.filter(item => this.isItemVisible(item));
	}

	isSection(item: IMenuItem): boolean {
		return !oh.isNilOrEmpty(item.children);
	}

	isSectionExpanded(section: IMenuItem, siblings: IMenuItem[]): boolean {
		const sections = this.getVisibleItems(siblings).filter(item => this.isSection(item));
		const expandedSection = sections.find(item => this._expandedSectionNames.includes(item.name)) ?? sections[0];
		return expandedSection?.name === section.name;
	}

	isSectionActive(section: IMenuItem): boolean {
		return this.getVisibleItems(section.children).some(item => this.isSection(item) ? this.isSectionActive(item) : this.isRouteActive(item.route));
	}

	expandSection(section: IMenuItem, siblings: IMenuItem[]): void {
		const siblingNames = siblings.filter(item => this.isSection(item)).map(item => item.name);
		this._expandedSectionNames = [...this._expandedSectionNames.filter(name => !siblingNames.includes(name)), section.name];
		this._localStorageService.setItem(AppConsts.MenuExpandedSectionsKey, this._expandedSectionNames);
	}

	logout(): void {
		this._accountService.logout();
		this._router.navigate([UrlConsts.LoginUrl]);
	}

	private isItemVisible(item: IMenuItem): boolean {
		if (item.isAnonymousOnly && this.isAuthenticated) {
			return false;
		}

		if (item.isHiddenWhenRegistrationIsClosed && !this._applicationVariableService.isRegistrationEnabled()) {
			return false;
		}

		if (!sh.isNilOrEmpty(item.permission) && !this.isGranted(item.permission)) {
			return false;
		}

		return !this.isSection(item) || item.children.some(child => this.isItemVisible(child));
	}

	private isRouteActive(route: string): boolean {
		return !sh.isNilOrEmpty(route) && isActive(route, this._router, SidebarComponent.ActiveRouteMatchOptions)();
	}

	private expandActiveSections(items: IMenuItem[]): void {
		const activeSection = this.getVisibleItems(items).find(item => this.isSection(item) && this.isSectionActive(item));
		if (oh.isNil(activeSection)) {
			return;
		}

		if (!this.isSectionExpanded(activeSection, items)) {
			this.expandSection(activeSection, items);
		}

		this.expandActiveSections(activeSection.children);
	}
}
