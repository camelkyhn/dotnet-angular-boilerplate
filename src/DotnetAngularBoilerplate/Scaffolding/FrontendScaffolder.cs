using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DotnetAngularBoilerplate.Commands;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class FrontendScaffolder
    {
        private readonly EntityDefinition _entity;
        private readonly string _frontendPath;
        private readonly string _newLine;

        public FrontendScaffolder(EntityDefinition entity, string frontendPath)
        {
            _entity = entity;
            _frontendPath = frontendPath;
            _newLine = SourceFile.DetectNewLine(SourcePath("shared", "components", "sidebar", "menu.ts"));
        }

        private string E => _entity.Name;

        private string C => _entity.CamelName;

        private string A => _entity.Area;

        private string Permission => "PermissionConsts." + _entity.PermissionName;

        private string AreaFolder => Path.Combine(_frontendPath, "src", "app", _entity.AreaKebabName);

        private string EntityFolder => Path.Combine(AreaFolder, _entity.PluralKebabName);

        private string ImportBase => $"@app/{_entity.AreaKebabName}/{_entity.PluralKebabName}";

        public IReadOnlyList<string> Write()
        {
            var writtenList = new List<string>();
            void WriteFile(string path, string content)
            {
                SourceFile.WriteNew(path, content, _newLine);
                writtenList.Add(path);
            }

            var createOrUpdateFolder = Path.Combine(EntityFolder, "components", "create-or-update-" + _entity.KebabName);
            var infoFolder = Path.Combine(EntityFolder, "components", _entity.KebabName + "-info");
            WriteFile(Path.Combine(EntityFolder, _entity.PluralKebabName + ".component.ts"), CreateListComponent());
            WriteFile(Path.Combine(EntityFolder, _entity.PluralKebabName + ".component.html"), CreateListTemplate());
            WriteFile(Path.Combine(EntityFolder, _entity.PluralKebabName + ".module.ts"), CreateEntityModule());
            WriteFile(Path.Combine(createOrUpdateFolder, "create-or-update-" + _entity.KebabName + ".component.ts"), CreateFormComponent());
            WriteFile(Path.Combine(createOrUpdateFolder, "create-or-update-" + _entity.KebabName + ".component.html"), CreateFormTemplate());
            WriteFile(Path.Combine(infoFolder, _entity.KebabName + "-info.component.ts"), CreateInfoComponent());
            WriteFile(Path.Combine(infoFolder, _entity.KebabName + "-info.component.html"), CreateInfoTemplate());

            AddRoute(WriteFile);
            AddMenuItem();
            AddPermissionConsts();
            AddRealtimeConst();
            AddControllerProxyProvider();
            return writtenList;
        }

        private string SourcePath(params string[] pathList)
        {
            return Path.Combine([_frontendPath, "src", .. pathList]);
        }

        private string DisplayValue(string viewDto)
        {
            var display = _entity.DisplayProperty;
            return display == null ? $"String({viewDto}.{C}.id)" : $"{viewDto}.{C}.{display.CamelName}";
        }

        private static string ColumnType(EntityProperty property)
        {
            return property.IsString ? "Text" : property.IsBoolean ? "Boolean" : "Number";
        }

        private string CreateListComponent()
        {
            var headerList = new List<string> { $"\t\t\t<IDataTableHeader>{{key: \"Id\", name: this.l(\"Id\"), isSortable: true, sortingPropertyName: \"Id\", isHidden: true}}," };
            headerList.AddRange(_entity.PropertyList.Select(x => $"\t\t\t<IDataTableHeader>{{key: \"{x.Name}\", name: this.l(\"{x.Name}\"),{(x.IsString ? " class: \"text-start\"," : string.Empty)} isSortable: true, sortingPropertyName: \"{x.Name}\"}},"));
            headerList.Add("\t\t\t<IDataTableHeader>{key: \"Creation\", name: this.l(\"Creation\"), isSortable: true, sortingPropertyName: \"CreationTime\", isHidden: true},");
            headerList.Add("\t\t\t<IDataTableHeader>{key: \"Creator\", name: this.l(\"Creator\"), class: \"text-start\", isSortable: true, sortingPropertyName: \"CreatorUser.FullName\", isHidden: true},");
            headerList.Add("\t\t\t<IDataTableHeader>{key: \"LastModification\", name: this.l(\"LastModification\"), isSortable: true, sortingPropertyName: \"LastModificationTime\"},");
            headerList.Add("\t\t\t<IDataTableHeader>{key: \"LastModifier\", name: this.l(\"LastModifier\"), class: \"text-start\", isSortable: true, sortingPropertyName: \"LastModifierUser.FullName\", isHidden: true}");
            var columnList = new List<string> { $"\t\t\t\t<IDataTableRowColumn>{{value: viewDto.{C}.id, type: DataTableRowColumnType.Number}}," };
            columnList.AddRange(_entity.PropertyList.Select(x => $"\t\t\t\t<IDataTableRowColumn>{{value: viewDto.{C}.{x.CamelName}{(x.IsString && x.IsNullable ? " || \"-\"" : string.Empty)}, type: DataTableRowColumnType.{ColumnType(x)}{(x.IsString ? ", class: \"text-start\"" : string.Empty)}}},"));
            columnList.Add("\t\t\t\t<IDataTableRowColumn>{value: viewDto.creator.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.creator.fullName ?? undefined},");
            columnList.Add("\t\t\t\tcreateUserColumn(viewDto.creator.fullName, viewDto.creator.imageFileRecordId),");
            columnList.Add("\t\t\t\t<IDataTableRowColumn>{value: viewDto.lastModifier.auditedTime, type: DataTableRowColumnType.DateTime, tooltip: viewDto.lastModifier.fullName ?? undefined},");
            columnList.Add("\t\t\t\tcreateUserColumn(viewDto.lastModifier.fullName, viewDto.lastModifier.imageFileRecordId)");
            var editValues = string.Join(", ", new[] { $"id: dto.{C}.id" }.Concat(_entity.PropertyList.Select(x => $"{x.CamelName}: dto.{C}.{x.CamelName}")));
            var display = _entity.DisplayProperty;
            var sorting = display?.Name ?? "Id";
            var getList = display == null ? "request => this._" + C + "Controller.getList(request)" : "request => this._" + C + "Controller.getList({...request, text: this.searchText})";
            var searchMembers = display == null ? string.Empty : $$"""


                	searchText: string;
                """;
            var searchMethods = display == null ? string.Empty : $$"""
                	isSearchClear(): boolean {
                		return this.SH.isNilOrEmpty(this.searchText);
                	}

                	clearSearch(): void {
                		this.searchText = undefined;
                		this.{{C}}List.search();
                	}


                """;
            return $$"""
                import {ChangeDetectionStrategy, Component, Injector, OnInit} from "@angular/core";
                import {takeUntilDestroyed} from "@angular/core/rxjs-interop";
                import {AppComponentBase} from "@shared/bases/app-component-base";
                import {{{E}}ControllerProxy, Get{{E}}ForViewDto, CreateOrUpdate{{E}}Dto} from "@shared/controller-proxies/controller-proxies";
                import {DataTableRowColumnType, IDataTable, IDataTableHeader, IDataTableRow, IDataTableRowAction, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
                import {PermissionConsts} from "@shared/constants/PermissionConsts";
                import {RealtimeConsts} from "@shared/constants/RealtimeConsts";
                import {RealtimeService} from "@shared/services/realtime.service";
                import {DataTableStateService} from "@shared/services/data-table-state.service";
                import {createUserColumn} from "@shared/helpers/DataTableColumnHelper";
                import {DataTableHelper} from "@shared/helpers/DataTableHelper";
                import {CreateOrUpdate{{E}}Component} from "{{ImportBase}}/components/create-or-update-{{_entity.KebabName}}/create-or-update-{{_entity.KebabName}}.component";
                import {{{E}}InfoComponent} from "{{ImportBase}}/components/{{_entity.KebabName}}-info/{{_entity.KebabName}}-info.component";

                @Component({
                	templateUrl: "./{{_entity.PluralKebabName}}.component.html",
                	changeDetection: ChangeDetectionStrategy.Eager,
                	standalone: false
                })
                export class {{_entity.Plural}}Component extends AppComponentBase implements OnInit {

                	dataTable: IDataTable<Get{{E}}ForViewDto> = {
                		key: "{{A}}.{{E}}.{{E}}List",
                		headers: [
                {{string.Join("\n", headerList)}}
                		],
                		currentSortingPropertyName: "{{sorting}}",
                		sortingOrder: "asc",
                		isPaginationEnabled: true,
                		pagination: {
                			pageNumber: 1,
                			pageSize: 10,
                			totalCount: 0,
                			pageSizeOptions: [10, 25, 50, 100]
                		},
                		rows: [],
                		isActionsEnabled: this.isGrantedAny({{Permission}}Get, {{Permission}}CreateOrUpdate, {{Permission}}Delete),
                		actionsLabel: this.l("Actions"),
                		isColumnSelectionEnabled: true,
                		exportFileName: this.l("{{_entity.Plural}}"),
                		exportPage: pageNumber => this.{{C}}List.getExportPage(pageNumber)
                	};

                	readonly {{C}}List = new DataTableHelper<Get{{E}}ForViewDto>({
                		dataTable: this.dataTable,
                		getList: {{getList}},
                		mapToRow: viewDto => this.mapToRow(viewDto),
                		onError: error => this.handleErrorResponse(error)
                	});{{searchMembers}}

                	constructor(injector: Injector,
                		private readonly _{{C}}Controller: {{E}}ControllerProxy,
                		private readonly _realtimeService: RealtimeService,
                		private readonly _dataTableStateService: DataTableStateService
                	) {
                		super(injector);
                		if (this.isGranted({{Permission}}GetList)) {
                			this._realtimeService.listenGroup(RealtimeConsts.groupEntity(RealtimeConsts.{{E}}Entity), RealtimeConsts.methodEntityChange(RealtimeConsts.{{E}}Entity)).pipe(takeUntilDestroyed()).subscribe(() => this.{{C}}List.requestRefresh());
                			this._realtimeService.reconnect.pipe(takeUntilDestroyed()).subscribe(() => this.{{C}}List.requestRefresh());
                		}
                	}

                	ngOnInit(): void {
                		if (this.isGranted({{Permission}}GetList)) {
                			this._dataTableStateService.restore(this.dataTable);
                			this.{{C}}List.load();
                		}
                	}

                {{searchMethods}}	openCreateModal(): void {
                		this.openCreateOrUpdateModal(this.l("Create"), new CreateOrUpdate{{E}}Dto());
                	}

                	onEditAction(dto: Get{{E}}ForViewDto): void {
                		this.openCreateOrUpdateModal(this.l("Update"), new CreateOrUpdate{{E}}Dto({{{editValues}}}));
                	}

                	onDetailsAction(dto: Get{{E}}ForViewDto): void {
                		this.uiModalService.show({
                			title: this.l("Details"),
                			component: {{E}}InfoComponent,
                			componentInputs: {{{C}}Id: dto.{{C}}.id},
                			isConfirmButtonVisible: false
                		});
                	}

                	onDeleteAction(dto: Get{{E}}ForViewDto): void {
                		this.uiModalService.warning(this.l("Delete{{E}}Warning", {{DisplayValue("dto")}}), this.l("AreYouSure"), {confirmButtonText: this.l("Delete"), confirmButtonClass: "btn-danger"}).then(modalResult => {
                			if (!modalResult.isConfirmed) {
                				return;
                			}

                			this._{{C}}Controller.delete(dto.{{C}}.id).subscribe({
                				next: () => {
                					this.uiToastService.success(this.l("DeletedSuccessfully", {{DisplayValue("dto")}}));
                				},
                				error: error => this.handleErrorResponse(error)
                			});
                		});
                	}

                	private openCreateOrUpdateModal(title: string, dto: CreateOrUpdate{{E}}Dto): void {
                		this.uiModalService.show({
                			title: title,
                			component: CreateOrUpdate{{E}}Component,
                			componentInputs: {dto: dto},
                			isConfirmButtonVisible: false,
                			isDismissedOnBackdropClick: false
                		});
                	}

                	private mapToRow(viewDto: Get{{E}}ForViewDto): IDataTableRow<Get{{E}}ForViewDto> {
                		return <IDataTableRow<Get{{E}}ForViewDto>>{
                			data: viewDto,
                			trackingKey: viewDto.{{C}}.id,
                			columns: [
                {{string.Join("\n", columnList)}}
                			],
                			actions: this.getRowActions()
                		};
                	}

                	private getRowActions(): IDataTableRowAction<Get{{E}}ForViewDto>[] {
                		let actions: IDataTableRowAction<Get{{E}}ForViewDto>[] = [];
                		if (this.isGranted({{Permission}}Get)) {
                			actions.push({tooltip: this.l("Details"), actionFunction: dto => this.onDetailsAction(dto), iconClassName: "ti ti-info-circle"});
                		}

                		if (this.isGranted({{Permission}}CreateOrUpdate)) {
                			actions.push({tooltip: this.l("Edit"), actionFunction: dto => this.onEditAction(dto), iconClassName: "ti ti-edit"});
                		}

                		if (this.isGranted({{Permission}}Delete)) {
                			actions.push({tooltip: this.l("Delete"), actionFunction: dto => this.onDeleteAction(dto), iconClassName: "ti ti-trash"});
                		}

                		return actions;
                	}
                }
                """;
        }

        private string CreateListTemplate()
        {
            var search = _entity.DisplayProperty == null ? string.Empty : $$$"""
                		@if (isGranted({{{Permission}}}GetList)) {
                			<div class="position-relative flex-grow-1">
                				<i class="ti ti-search position-absolute top-50 start-0 translate-middle-y ms-3 text-body-secondary pe-none" aria-hidden="true"></i>
                				<input [(ngModel)]="searchText" (ngModelChange)="{{{C}}}List.requestSearch()" class="form-control ps-5" [placeholder]="l('Search')" type="search" id="searchText" name="searchText" [attr.aria-label]="l('Search')">
                			</div>
                			@if (!isSearchClear()) {
                				<button (click)="clearSearch()" class="btn btn-danger d-flex align-items-center gap-1" type="button" animate.enter="ui-expand-inline-enter" animate.leave="ui-expand-inline-leave" [attr.aria-label]="l('Clear')">
                					<i class="ti ti-trash" aria-hidden="true"></i>
                					<span class="d-none d-sm-inline fw-bold fs-7">{{l("Clear")}}</span>
                				</button>
                			}
                		}

                """;
            return $$$"""
                <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-1">
                	<div class="d-flex flex-wrap align-items-center gap-2 flex-grow-1 flex-sm-grow-0">
                {{{search}}}	</div>
                	@if (isGranted({{{Permission}}}CreateOrUpdate)) {
                		<button type="button" class="btn btn-success d-flex align-items-center gap-1" [attr.aria-label]="l('Create')" (click)="openCreateModal()">
                			<i class="ti ti-plus" aria-hidden="true"></i>
                			<span class="d-none d-sm-inline fw-bold fs-7">{{l("Create")}}</span>
                		</button>
                	}
                </div>
                @if (isGranted({{{Permission}}}GetList)) {
                	<app-data-table [dataTable]="dataTable" (onSortingChange)="{{{C}}}List.load()" (onPaginationChange)="{{{C}}}List.load()"></app-data-table>
                }
                """;
        }

        private string CreateEntityModule()
        {
            return $$"""
                import {NgModule} from "@angular/core";
                import {CommonModule} from "@angular/common";
                import {FormsModule} from "@angular/forms";
                import {RouterModule} from "@angular/router";
                import {SharedModule} from "@shared/shared.module";
                import {ControllerProxyModule} from "@shared/controller-proxies/controller-proxy.module";
                import {{{_entity.Plural}}Component} from "{{ImportBase}}/{{_entity.PluralKebabName}}.component";
                import {CreateOrUpdate{{E}}Component} from "{{ImportBase}}/components/create-or-update-{{_entity.KebabName}}/create-or-update-{{_entity.KebabName}}.component";
                import {{{E}}InfoComponent} from "{{ImportBase}}/components/{{_entity.KebabName}}-info/{{_entity.KebabName}}-info.component";

                @NgModule({
                	imports: [
                		RouterModule.forChild([{path: "", component: {{_entity.Plural}}Component, pathMatch: "full"}]),
                		CommonModule,
                		FormsModule,
                		SharedModule,
                		ControllerProxyModule
                	],
                	declarations: [
                		{{_entity.Plural}}Component,
                		CreateOrUpdate{{E}}Component,
                		{{E}}InfoComponent
                	]
                })
                export class {{_entity.Plural}}Module {
                }
                """;
        }

        private string CreateFormComponent()
        {
            var display = _entity.DisplayProperty == null ? "String(this.dto.id ?? \"\")" : $"this.dto.{_entity.DisplayProperty.CamelName}";
            return $$"""
                import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input} from "@angular/core";
                import {NgForm} from "@angular/forms";
                import {AppComponentBase} from "@shared/bases/app-component-base";
                import {CreateOrUpdate{{E}}Dto, {{E}}ControllerProxy} from "@shared/controller-proxies/controller-proxies";
                import {ModalRef} from "@shared/models/ui/ModalModels";

                @Component({
                	selector: "app-create-or-update-{{_entity.KebabName}}",
                	templateUrl: "./create-or-update-{{_entity.KebabName}}.component.html",
                	changeDetection: ChangeDetectionStrategy.Eager,
                	standalone: false
                })
                export class CreateOrUpdate{{E}}Component extends AppComponentBase {

                	@Input() dto: CreateOrUpdate{{E}}Dto = new CreateOrUpdate{{E}}Dto();

                	isSaving: boolean = false;

                	constructor(injector: Injector,
                		private readonly _cdr: ChangeDetectorRef,
                		private readonly _{{C}}Controller: {{E}}ControllerProxy,
                		private readonly _modalRef: ModalRef
                	) {
                		super(injector);
                	}

                	save(form: NgForm): void {
                		this.setSaving(true);
                		this._{{C}}Controller.createOrUpdate(this.dto).subscribe({
                			next: () => {
                				this.setSaving(false);
                				this.uiToastService.success(this.l("SavedSuccessfully", {{display}}));
                				this._modalRef.confirm();
                			},
                			error: error => {
                				this.setSaving(false);
                				this.handleErrorResponse(error, form);
                			}
                		});
                	}

                	close(): void {
                		this._modalRef.dismiss();
                	}

                	private setSaving(isSaving: boolean): void {
                		this.isSaving = isSaving;
                		if (isSaving) {
                			this._modalRef.showLoading();
                		} else {
                			this._modalRef.hideLoading();
                		}

                		this._cdr.markForCheck();
                	}
                }
                """;
        }

        private static string FormField(EntityProperty property)
        {
            var name = property.CamelName;
            if (property.IsBoolean)
            {
                return $$$"""
                    		<div class="form-check mb-3">
                    			<input [(ngModel)]="dto.{{{name}}}" type="checkbox" class="form-check-input" id="{{{name}}}" name="{{{name}}}">
                    			<label for="{{{name}}}" class="form-check-label">{{l("{{{property.Name}}}")}}</label>
                    		</div>
                    """;
            }

            var attributeList = new List<string>();
            if (property.IsRequired)
            {
                attributeList.Add("required");
            }

            if (property.IsString)
            {
                var maximum = property.MaxLength?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "MaxLengths.LargeText";
                if (property.IsRequired)
                {
                    attributeList.Add($"[minlength]=\"{(property.MaxLength == null ? "MinLengths.LargeText" : "1")}\"");
                }

                attributeList.Add($"[maxlength]=\"{maximum}\"");
            }

            var type = property.IsString ? "text" : "number";
            var step = property.Type == "decimal" ? " step=\"any\"" : string.Empty;
            var attributes = attributeList.Count == 0 ? string.Empty : " " + string.Join(" ", attributeList);
            return $$$"""
                		<div class="mb-3">
                			<label for="{{{name}}}" class="form-label">{{l("{{{property.Name}}}")}}</label>
                			<input [(ngModel)]="dto.{{{name}}}" type="{{{type}}}"{{{step}}} class="form-control" id="{{{name}}}" name="{{{name}}}" #{{{name}}}Model="ngModel" [class.is-invalid]="FH.areErrorsVisible({{{name}}}Model)"{{{attributes}}}>
                			<app-validation-message [control]="{{{name}}}Model"></app-validation-message>
                		</div>
                """;
        }

        private string CreateFormTemplate()
        {
            return $$$"""
                <form (ngSubmit)="save(createOrUpdateForm)" #createOrUpdateForm="ngForm" class="text-start">
                	<fieldset [disabled]="isSaving">
                {{{string.Join("\n", _entity.PropertyList.Select(FormField))}}}

                		<div class="d-flex justify-content-end align-items-center gap-2">
                			<button type="button" class="btn btn-secondary" (click)="close()">{{l("Cancel")}}</button>
                			<button type="submit" class="btn btn-primary d-flex align-items-center gap-2" [disabled]="!createOrUpdateForm.valid">
                				@if (isSaving) {
                					<span class="spinner-border spinner-border-sm" aria-hidden="true"></span>
                				}
                				{{l("Save")}}
                			</button>
                		</div>
                	</fieldset>
                </form>
                """;
        }

        private string CreateInfoComponent()
        {
            return $$"""
                import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
                import {AppComponentBase} from "@shared/bases/app-component-base";
                import {Get{{E}}ForViewDto, {{E}}ControllerProxy} from "@shared/controller-proxies/controller-proxies";
                import {ModalRef} from "@shared/models/ui/ModalModels";
                import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

                @Component({
                	selector: "app-{{_entity.KebabName}}-info",
                	templateUrl: "./{{_entity.KebabName}}-info.component.html",
                	styles: [".{{_entity.KebabName}}-info-loading { height: 10rem; }"],
                	changeDetection: ChangeDetectionStrategy.Eager,
                	standalone: false
                })
                export class {{E}}InfoComponent extends AppComponentBase implements OnInit {

                	@Input() {{C}}Id: number;

                	view: Get{{E}}ForViewDto;
                	isLoading: boolean = true;

                	constructor(injector: Injector,
                		private readonly _cdr: ChangeDetectorRef,
                		private readonly _{{C}}Controller: {{E}}ControllerProxy,
                		private readonly _modalRef: ModalRef
                	) {
                		super(injector);
                	}

                	ngOnInit(): void {
                		this._{{C}}Controller.get(this.{{C}}Id).subscribe({
                			next: result => {
                				this.view = result;
                				this.isLoading = false;
                				this._cdr.markForCheck();
                			},
                			error: error => {
                				this.handleErrorResponse(error);
                				this.close();
                			}
                		});
                	}

                	getImageUrl(imageFileRecordId: string | undefined): string | undefined {
                		return getFileRecordUrl(imageFileRecordId);
                	}

                	close(): void {
                		this._modalRef.dismiss();
                	}
                }
                """;
        }

        private string InfoRow(EntityProperty property)
        {
            var value = property.IsBoolean
                ? $"{{{{view.{C}.{property.CamelName} ? l(\"Yes\") : l(\"No\")}}}}"
                : property.IsNullable || property.IsString ? $"{{{{view.{C}.{property.CamelName} ?? \"-\"}}}}" : $"{{{{view.{C}.{property.CamelName}}}}}";
            return $"\t\t\t\t<dt class=\"col-5 col-sm-4 text-muted fw-normal\">{{{{l(\"{property.Name}\")}}}}</dt>\n\t\t\t\t<dd class=\"col-7 col-sm-8 mb-0 text-break\">{value}</dd>";
        }

        private string CreateInfoTemplate()
        {
            var title = _entity.DisplayProperty == null ? $"#{{{{view.{C}.id}}}}" : $"{{{{view.{C}.{_entity.DisplayProperty.CamelName}}}}}";
            return $$$"""
                <div class="text-start">
                	@if (isLoading) {
                		<div class="{{{_entity.KebabName}}}-info-loading d-flex align-items-center justify-content-center">
                			<span class="spinner-border text-primary" role="status" [attr.aria-label]="l('Loading')"></span>
                		</div>
                	} @else {
                		<div class="d-flex flex-column gap-3" animate.enter="ui-fade-enter">
                			<div class="d-flex align-items-center justify-content-between gap-2">
                				<h3 class="fs-5 fw-bold mb-0 text-break">{{{title}}}</h3>
                				@if (view.isCreatedByCurrentUser) {
                					<span class="badge text-bg-primary">{{l("CreatedByYou")}}</span>
                				}
                			</div>

                			<dl class="row g-2 mb-0">
                				<dt class="col-5 col-sm-4 text-muted fw-normal">{{l("Id")}}</dt>
                				<dd class="col-7 col-sm-8 mb-0">{{view.{{{C}}}.id}}</dd>
                {{{string.Join("\n", _entity.PropertyList.Select(InfoRow))}}}
                				<dt class="col-5 col-sm-4 text-muted fw-normal">{{l("Creation")}}</dt>
                				<dd class="col-7 col-sm-8 mb-0">
                					<ng-container [ngTemplateOutlet]="auditorTemplate" [ngTemplateOutletContext]="{auditor: view.creator}"></ng-container>
                				</dd>
                				<dt class="col-5 col-sm-4 text-muted fw-normal">{{l("LastModification")}}</dt>
                				<dd class="col-7 col-sm-8 mb-0">
                					<ng-container [ngTemplateOutlet]="auditorTemplate" [ngTemplateOutletContext]="{auditor: view.lastModifier}"></ng-container>
                				</dd>
                			</dl>
                		</div>
                	}

                	<div class="d-flex justify-content-end mt-3">
                		<button type="button" class="btn btn-secondary" (click)="close()">{{l("Close")}}</button>
                	</div>
                </div>

                <ng-template #auditorTemplate let-auditor="auditor">
                	<span class="d-flex flex-column">
                		<span>{{auditor.auditedTime | date: "yyyy-MM-dd HH:mm"}}</span>
                		@if (auditor.fullName) {
                			<span class="d-flex align-items-center gap-1 fs-7 text-muted text-break">
                				<app-avatar [imageUrl]="getImageUrl(auditor.imageFileRecordId)" [name]="auditor.fullName"></app-avatar>
                				{{auditor.fullName}}
                			</span>
                		}
                	</span>
                </ng-template>
                """;
        }

        private string RouteObject(string indent)
        {
            return $"{indent}{{\n{indent}\tpath: \"{E}\",\n{indent}\tloadChildren: () => import(\"./{_entity.PluralKebabName}/{_entity.PluralKebabName}.module\").then(m => m.{_entity.Plural}Module),\n{indent}\tdata: {{permission: {Permission}}},\n{indent}\tcanActivate: [AppRouteGuard]\n{indent}}}";
        }

        private void AddRoute(Action<string, string> writeFile)
        {
            var routingPath = Directory.Exists(AreaFolder) ? Directory.EnumerateFiles(AreaFolder, "*-routing.module.ts").FirstOrDefault() : null;
            if (routingPath == null)
            {
                CreateArea(writeFile);
                return;
            }

            var file = SourceFile.Read(routingPath);
            var childrenIndex = file.Content.IndexOf("children: [", StringComparison.Ordinal);
            if (childrenIndex < 0)
            {
                throw new CommandException($"'{routingPath}' has no child routes, so the route could not be added.");
            }

            var closingIndex = FindClosingBracket(file.Content, childrenIndex + "children: ".Length);
            var lineStart = file.Content.LastIndexOf('\n', closingIndex) + 1;
            var indent = file.Content[lineStart..closingIndex] + "\t";
            var previous = file.Content[..lineStart].TrimEnd();
            var separator = previous.EndsWith('[') || previous.EndsWith(',') ? string.Empty : ",";
            file.Content = previous + separator + "\n" + RouteObject(indent) + "\n" + file.Content[lineStart..];
            if (!file.Contains("PermissionConsts}"))
            {
                AddImport(file, "import {PermissionConsts} from \"@shared/constants/PermissionConsts\";");
            }

            if (!file.Contains("AppRouteGuard}"))
            {
                AddImport(file, "import {AppRouteGuard} from \"@shared/guards/auth/auth-route-guard\";");
            }

            file.Save();
        }

        private static void AddImport(SourceFile file, string import)
        {
            var lastImport = file.Content.LastIndexOf("\nimport ", StringComparison.Ordinal);
            var lineEnd = file.Content.IndexOf('\n', lastImport + 1);
            file.Content = file.Content.Insert(lineEnd + 1, import + "\n");
        }

        private static int FindClosingBracket(string content, int openIndex)
        {
            var depth = 0;
            for (var index = openIndex; index < content.Length; index++)
            {
                if (content[index] == '[' || content[index] == '{' || content[index] == '(')
                {
                    depth++;
                }
                else if (content[index] == ']' || content[index] == '}' || content[index] == ')')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return index;
                    }
                }
            }

            throw new CommandException("A bracket is not closed.");
        }

        private void CreateArea(Action<string, string> writeFile)
        {
            var area = _entity.AreaKebabName;
            var areaClass = A + "Area";
            writeFile(Path.Combine(AreaFolder, area + "-area.component.ts"), $$"""
                import {ChangeDetectionStrategy, Component, Injector} from "@angular/core";
                import {AppComponentBase} from "@shared/bases/app-component-base";

                @Component({
                	templateUrl: "./{{area}}-area.component.html",
                	changeDetection: ChangeDetectionStrategy.Eager,
                	standalone: false
                })
                export class {{areaClass}}Component extends AppComponentBase {

                	constructor(injector: Injector) {
                		super(injector);
                	}
                }
                """);
            writeFile(Path.Combine(AreaFolder, area + "-area.component.html"), $$"""
                <div class="{{area}}-area h-100 w-100">
                	<div class="container my-1">
                		<router-outlet></router-outlet>
                	</div>
                </div>
                """);
            writeFile(Path.Combine(AreaFolder, area + "-area.module.ts"), $$"""
                import {CommonModule} from "@angular/common";
                import {NgModule} from "@angular/core";
                import {RouterOutlet} from "@angular/router";
                import {SharedModule} from "@shared/shared.module";
                import {{{areaClass}}RoutingModule} from "@app/{{area}}/{{area}}-area-routing.module";
                import {{{areaClass}}Component} from "@app/{{area}}/{{area}}-area.component";

                @NgModule({
                	imports: [
                		CommonModule,
                		SharedModule,
                		{{areaClass}}RoutingModule,
                		RouterOutlet
                	],
                	declarations: [
                		{{areaClass}}Component
                	]
                })
                export class {{areaClass}}Module {
                }
                """);
            writeFile(Path.Combine(AreaFolder, area + "-area-routing.module.ts"), $$"""
                import {NgModule} from "@angular/core";
                import {RouterModule} from "@angular/router";
                import {AppRouteGuard} from "@shared/guards/auth/auth-route-guard";
                import {PermissionConsts} from "@shared/constants/PermissionConsts";
                import {{{areaClass}}Component} from "@app/{{area}}/{{area}}-area.component";

                @NgModule({
                	imports: [
                		RouterModule.forChild([
                			{
                				path: "",
                				component: {{areaClass}}Component,
                				children: [
                {{RouteObject("\t\t\t\t\t")}}
                				]
                			}
                		])
                	],
                	exports: [
                		RouterModule
                	]
                })
                export class {{areaClass}}RoutingModule {
                }
                """);
            var rootRouting = SourceFile.Read(SourcePath("root-routing.module.ts"));
            var rootRoute = $"\t{{\n\t\tpath: \"{A}\",\n\t\tloadChildren: () => import(\"@app/{area}/{area}-area.module\").then(m => m.{areaClass}Module)\n\t}},\n";
            rootRouting.InsertBefore("\t{\n\t\tpath: \"Home\",", rootRoute);
            rootRouting.Save();
        }

        private void AddMenuItem()
        {
            var file = SourceFile.Read(SourcePath("shared", "components", "sidebar", "menu.ts"));
            var item = $"{{name: \"{_entity.Plural}\", iconClassName: \"ti {_entity.IconClassName}\", route: \"/{A}/{E}\", permission: {Permission}}}";
            var groupIndex = file.Content.IndexOf($"name: \"{A}\",", StringComparison.Ordinal);
            if (groupIndex >= 0)
            {
                var childrenIndex = file.Content.IndexOf("children: [", groupIndex, StringComparison.Ordinal);
                var closingIndex = FindClosingBracket(file.Content, childrenIndex + "children: ".Length);
                var lineStart = file.Content.LastIndexOf('\n', closingIndex) + 1;
                var indent = file.Content[lineStart..closingIndex] + "\t";
                var previous = file.Content[..lineStart].TrimEnd();
                var separator = previous.EndsWith('[') || previous.EndsWith(',') ? string.Empty : ",";
                file.Content = previous + separator + "\n" + indent + item + "\n" + file.Content[lineStart..];
            }
            else
            {
                var itemsIndex = file.Content.IndexOf("Items: IMenuItem[] = [", StringComparison.Ordinal);
                var closingIndex = FindClosingBracket(file.Content, itemsIndex + "Items: IMenuItem[] = ".Length);
                var lineStart = file.Content.LastIndexOf('\n', closingIndex) + 1;
                var previous = file.Content[..lineStart].TrimEnd();
                var separator = previous.EndsWith(',') ? string.Empty : ",";
                var group = $"\t\t{{\n\t\t\tname: \"{A}\",\n\t\t\ticonClassName: \"ti ti-folder\",\n\t\t\tchildren: [\n\t\t\t\t{item}\n\t\t\t]\n\t\t}}";
                file.Content = previous + separator + "\n" + group + "\n" + file.Content[lineStart..];
            }

            file.Save();
        }

        private void AddPermissionConsts()
        {
            var file = SourceFile.Read(SourcePath("shared", "constants", "PermissionConsts.ts"));
            var name = _entity.PermissionName;
            var value = $"{A}.{E}";
            var lineList = new List<string> { string.Empty, $"\tpublic static {name}: string = \"{value}\";" };
            lineList.AddRange(EntityDefinition.CrudActions.Select(action => $"\tpublic static {name}{action}: string = \"{value}.{action}\";"));
            file.InsertBefore("\n}", string.Join("\n", lineList), true);
            file.Save();
        }

        private void AddControllerProxyProvider()
        {
            var file = SourceFile.Read(SourcePath("shared", "controller-proxies", "controller-proxy.module.ts"));
            file.InsertAfterLastLineContaining("ApiControllerProxies.", $"\t\tApiControllerProxies.{E}ControllerProxy,");
            file.Save();
        }

        private void AddRealtimeConst()
        {
            var file = SourceFile.Read(SourcePath("shared", "constants", "RealtimeConsts.ts"));
            file.InsertAfterLastLineContaining("Entity: string = ", $"\tpublic static {E}Entity: string = \"{E}\";");
            file.Save();
        }
    }
}