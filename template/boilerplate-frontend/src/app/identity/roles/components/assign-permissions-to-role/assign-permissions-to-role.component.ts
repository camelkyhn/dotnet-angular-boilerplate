import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {forkJoin} from "rxjs";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AssignPermissionsToRoleDto, PermissionControllerProxy, PermissionDto, RoleDto, RolePermissionControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {IListItem} from "@shared/models/ui/ListModels";
import {ModalRef} from "@shared/models/ui/ModalModels";
import * as sh from "@shared/helpers/StringHelper";

@Component({
	selector: "app-assign-permissions-to-role",
	templateUrl: "./assign-permissions-to-role.component.html",
	styleUrls: ["./assign-permissions-to-role.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class AssignPermissionsToRoleComponent extends AppComponentBase implements OnInit {

	private static readonly NameSeparator = ".";

	@Input() role: RoleDto;

	permissionItems: IListItem<PermissionDto>[] = [];
	visiblePermissionItems: IListItem<PermissionDto>[] = [];
	searchText: string;
	isLoading: boolean = true;
	isLoaded: boolean = false;
	isSaving: boolean = false;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _permissionController: PermissionControllerProxy,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		forkJoin({
			permissionResult: this._permissionController.getList({isAllData: true, sortBy: "Name asc"}),
			rolePermissionResult: this._rolePermissionController.getList({roleId: this.role.id, isAllData: true})
		}).subscribe({
			next: ({permissionResult, rolePermissionResult}) => {
				this.isLoading = false;
				let assignedPermissionIdSet = new Set(rolePermissionResult.items.map(x => x.rolePermission.permissionId));
				this.permissionItems = this.createTree(permissionResult.items.map(x => x.permission), assignedPermissionIdSet);
				this.filterPermissionItems();
				this.isLoaded = true;

				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	getSelectedPermissionCount(): number {
		return this.getSelectedPermissionIds().length;
	}

	isSearchClear(): boolean {
		return sh.isNilOrEmpty(this.searchText);
	}

	clearSearch(): void {
		this.searchText = undefined;
		this.filterPermissionItems();
	}

	filterPermissionItems(): void {
		let searchText = this.searchText?.trim().toLocaleLowerCase() ?? "";
		if (searchText.length === 0) {
			this.visiblePermissionItems = this.permissionItems;
			return;
		}

		this.visiblePermissionItems = this.permissionItems.filter(item => {
			let isMatched = this.getAllItems([item]).some(x => x.data.name.toLocaleLowerCase().includes(searchText));
			if (isMatched) {
				item.isExpanded = true;
			}

			return isMatched;
		});
	}

	save(): void {
		this.startSaving();
		this._rolePermissionController.assignPermissionsToRole(new AssignPermissionsToRoleDto({
			roleId: this.role.id,
			permissionIdList: this.getSelectedPermissionIds()
		})).subscribe({
			next: () => {
				this.stopSaving();
				this.uiToastService.success(this.l("SavedSuccessfully", this.role.name));
				this._modalRef.confirm();
			},
			error: error => {
				this.stopSaving();
				this.handleErrorResponse(error);
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	private createTree(permissions: PermissionDto[], assignedPermissionIdSet: Set<number>): IListItem<PermissionDto>[] {
		let sortedPermissions = [...permissions].sort((x, y) => x.name.localeCompare(y.name));
		let itemsByName = new Map<string, IListItem<PermissionDto>>();
		let rootItems: IListItem<PermissionDto>[] = [];
		sortedPermissions.forEach(permission => {
			let areaItem = this.getOrCreateAreaItem(permission.name, itemsByName, rootItems);
			let parentItem = this.findParentItem(permission.name, itemsByName) ?? areaItem;
			let item = <IListItem<PermissionDto>>{
				data: permission,
				trackingKey: permission.id,
				label: parentItem ? permission.name.substring(parentItem.data.name.length + 1) : permission.name,
				isSelected: assignedPermissionIdSet.has(permission.id),
				children: []
			};
			itemsByName.set(permission.name, item);
			if (parentItem) {
				parentItem.children.push(item);
			} else {
				rootItems.push(item);
			}
		});

		this.getAllItems(rootItems)
			.filter(item => this.getAllItems(item.children).some(x => x.isSelected === true))
			.forEach(item => item.isSelected = true);

		return rootItems;
	}

	private getOrCreateAreaItem(name: string, itemsByName: Map<string, IListItem<PermissionDto>>, rootItems: IListItem<PermissionDto>[]): IListItem<PermissionDto> {
		let separatorIndex = name.indexOf(AssignPermissionsToRoleComponent.NameSeparator);
		if (separatorIndex <= 0) {
			return undefined;
		}

		let areaName = name.substring(0, separatorIndex);
		let areaItem = itemsByName.get(areaName);
		if (!areaItem) {
			areaItem = <IListItem<PermissionDto>>{
				data: new PermissionDto({id: undefined, name: areaName}),
				trackingKey: `area:${areaName}`,
				label: areaName,
				isExpanded: true,
				isSelectable: false,
				children: []
			};
			itemsByName.set(areaName, areaItem);
			rootItems.push(areaItem);
		}

		return areaItem;
	}

	private findParentItem(name: string, itemsByName: Map<string, IListItem<PermissionDto>>): IListItem<PermissionDto> {
		let separatorIndex = name.lastIndexOf(AssignPermissionsToRoleComponent.NameSeparator);
		while (separatorIndex > 0) {
			let parentItem = itemsByName.get(name.substring(0, separatorIndex));
			if (parentItem) {
				return parentItem;
			}

			separatorIndex = name.lastIndexOf(AssignPermissionsToRoleComponent.NameSeparator, separatorIndex - 1);
		}

		return undefined;
	}

	private getSelectedPermissionIds(): number[] {
		return this.getAllItems(this.permissionItems).filter(x => x.isSelectable !== false && x.isSelected === true).map(x => x.data.id);
	}

	private getAllItems(items: IListItem<PermissionDto>[]): IListItem<PermissionDto>[] {
		return (items ?? []).flatMap(x => [x, ...this.getAllItems(x.children)]);
	}

	private startSaving(): void {
		this.isSaving = true;
		this._modalRef.showLoading();
		this._cdr.markForCheck();
	}

	private stopSaving(): void {
		this.isSaving = false;
		this._cdr.detectChanges();
		this._modalRef.hideLoading();
	}
}