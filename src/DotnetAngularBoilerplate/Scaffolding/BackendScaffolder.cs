using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace DotnetAngularBoilerplate.Scaffolding
{
    public sealed class BackendScaffolder
    {
        private readonly EntityDefinition _entity;
        private readonly string _backendPath;
        private readonly string _newLine;

        public BackendScaffolder(EntityDefinition entity, string backendPath)
        {
            _entity = entity;
            _backendPath = backendPath;
            _newLine = SourceFile.DetectNewLine(ProjectPath("Storage", "DatabaseContext.cs"));
        }

        private string P => _entity.ProjectName;

        private string E => _entity.Name;

        private string A => _entity.Area;

        private string K => _entity.KeyType;

        public string EntityPath => ProjectPath("Middleware", "Entities", A, E + ".cs");

        public IReadOnlyList<string> Write()
        {
            var writtenList = new List<string>();
            void WriteFile(string path, string content)
            {
                SourceFile.WriteNew(path, content, _newLine);
                writtenList.Add(path);
            }

            WriteFile(EntityPath, CreateEntity());
            WriteFile(ProjectPath("Middleware", "Dtos", A, _entity.Plural, E + "Dto.cs"), CreateEntityDto());
            WriteFile(ProjectPath("Middleware", "Dtos", A, _entity.Plural, "CreateOrUpdate" + E + "Dto.cs"), CreateCreateOrUpdateDto());
            WriteFile(ProjectPath("Middleware", "Dtos", A, _entity.Plural, "Get" + E + "ForViewDto.cs"), CreateViewDto());
            WriteFile(ProjectPath("Middleware", "FilterDtos", A, E + "FilterDto.cs"), CreateFilterDto());
            WriteFile(ProjectPath("Storage", "Repositories", A, E + "Repository.cs"), CreateRepository());
            WriteFile(ProjectPath("Business", "Services", A, E + "Service.cs"), CreateService());
            WriteFile(ProjectPath("WebAPI", "Controllers", A, E + "Controller.cs"), CreateController());
            WriteFile(ProjectPath("Tests", "WebAPI", "Controllers", A, E + "ControllerTests.cs"), CreateControllerTests());

            AddArea();
            AddController();
            AddPermissions();
            AddRealtimeGroup();
            AddDbSet();
            AddMappings(WriteFile);
            AddControllerMocks();
            return writtenList;
        }

        private string ProjectPath(string project, params string[] pathList)
        {
            return Path.Combine([_backendPath, $"{P}.{project}", .. pathList]);
        }

        private static string Members(IEnumerable<string> blockList)
        {
            return string.Join("\n\n", blockList);
        }

        private static string StringLengthAttribute(EntityProperty property)
        {
            var maximum = property.MaxLength?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "MaxLengths.LargeText";
            if (!property.IsRequired)
            {
                return $"[StringLength({maximum})]";
            }

            var minimum = property.MaxLength == null ? "MinLengths.LargeText" : "1";
            return $"[StringLength({maximum}, MinimumLength = {minimum})]";
        }

        private string ValidatedProperty(EntityProperty property)
        {
            var lineList = new List<string>();
            if (property.IsString)
            {
                if (property.IsRequired)
                {
                    lineList.Add("        [Required]");
                }

                lineList.Add("        " + StringLengthAttribute(property));
            }

            lineList.Add($"        public {property.ClrType} {property.Name} {{ get; set; }}");
            return string.Join("\n", lineList);
        }

        private string PlainProperty(EntityProperty property)
        {
            return $"        public {property.ClrType} {property.Name} {{ get; set; }}";
        }

        private bool HasRequiredString => _entity.PropertyList.Any(x => x.IsString && x.IsRequired);

        private bool HasConstantLength => _entity.PropertyList.Any(x => x.IsString && x.MaxLength == null);

        private string CreateEntity()
        {
            var usingList = new List<string>();
            if (_entity.PropertyList.Any(x => x.IsString))
            {
                usingList.Add("using System.ComponentModel.DataAnnotations;");
            }

            usingList.Add("using System.ComponentModel.DataAnnotations.Schema;");
            usingList.Add($"using {P}.Middleware.Base.Entity;");
            usingList.Add($"using {P}.Middleware.Constants;");
            return $$"""
                {{string.Join("\n", usingList)}}

                namespace {{P}}.Middleware.Entities.{{A}}
                {
                    [Table(nameof({{E}}), Schema = Areas.{{A}})]
                    public class {{E}} : FullAuditedEntity<{{K}}>
                    {
                {{Members(_entity.PropertyList.Select(ValidatedProperty))}}
                    }
                }
                """;
        }

        private string CreateEntityDto()
        {
            return $$"""
                using {{P}}.Middleware.Base.Dto;

                namespace {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}}
                {
                    public class {{E}}Dto : EntityDto<{{K}}>
                    {
                {{Members(_entity.PropertyList.Select(PlainProperty))}}
                    }
                }
                """;
        }

        private string CreateCreateOrUpdateDto()
        {
            var usingList = new List<string>();
            if (_entity.PropertyList.Any(x => x.IsString))
            {
                usingList.Add("using System.ComponentModel.DataAnnotations;");
            }

            usingList.Add($"using {P}.Middleware.Base.Dto;");
            if (HasConstantLength)
            {
                usingList.Add($"using {P}.Middleware.Constants;");
            }

            return $$"""
                {{string.Join("\n", usingList)}}

                namespace {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}}
                {
                    public class CreateOrUpdate{{E}}Dto : EntityDto<{{K}}?>
                    {
                {{Members(_entity.PropertyList.Select(ValidatedProperty))}}
                    }
                }
                """;
        }

        private string CreateViewDto()
        {
            return $$"""
                using {{P}}.Middleware.Base.Dto;

                namespace {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}}
                {
                    public class Get{{E}}ForViewDto : BaseViewDto
                    {
                        public {{E}}Dto {{E}} { get; set; }
                    }
                }
                """;
        }

        private string CreateFilterDto()
        {
            if (_entity.DisplayProperty == null)
            {
                return $$"""
                    using {{P}}.Middleware.Base.Filter;

                    namespace {{P}}.Middleware.FilterDtos.{{A}}
                    {
                        public class {{E}}FilterDto : FilterDto
                        {
                        }
                    }
                    """;
            }

            return $$"""
                using System.ComponentModel.DataAnnotations;
                using {{P}}.Middleware.Base.Filter;
                using {{P}}.Middleware.Constants;

                namespace {{P}}.Middleware.FilterDtos.{{A}}
                {
                    public class {{E}}FilterDto : FilterDto
                    {
                        [StringLength(MaxLengths.LargeText)]
                        public string Text { get; set; }
                    }
                }
                """;
        }

        private string CreateRepository()
        {
            var sortableList = string.Join(",\n", _entity.PropertyList.Select(x => $"            nameof({E}.{x.Name})"));
            var display = _entity.DisplayProperty;
            if (display == null)
            {
                return $$"""
                    using System.Collections.Generic;
                    using {{P}}.Middleware.Attributes;
                    using {{P}}.Middleware.Entities.{{A}};
                    using {{P}}.Middleware.FilterDtos.{{A}};
                    using {{P}}.Middleware.Mapping;

                    namespace {{P}}.Storage.Repositories.{{A}}
                    {
                        public interface I{{E}}Repository : IRepository<{{K}}, {{E}}, {{E}}FilterDto>
                        {
                        }

                        [ScopedDependency]
                        public class {{E}}Repository : Repository<{{K}}, {{E}}, {{E}}FilterDto>, I{{E}}Repository
                        {
                            private static readonly string[] Sortable =
                            [
                    {{sortableList}}
                            ];

                            public {{E}}Repository(DatabaseContext context, IMapper mapper) : base(context, mapper)
                            {
                            }

                            protected override IReadOnlyCollection<string> SortableProperties => Sortable;
                        }
                    }
                    """;
            }

            return $$"""
                using System.Collections.Generic;
                using System.Linq;
                using {{P}}.Middleware.Attributes;
                using {{P}}.Middleware.Entities.{{A}};
                using {{P}}.Middleware.FilterDtos.{{A}};
                using {{P}}.Middleware.Mapping;
                using {{P}}.Storage.Extensions;
                using Microsoft.EntityFrameworkCore;

                namespace {{P}}.Storage.Repositories.{{A}}
                {
                    public interface I{{E}}Repository : IRepository<{{K}}, {{E}}, {{E}}FilterDto>
                    {
                    }

                    [ScopedDependency]
                    public class {{E}}Repository : Repository<{{K}}, {{E}}, {{E}}FilterDto>, I{{E}}Repository
                    {
                        private static readonly string[] Sortable =
                        [
                {{sortableList}}
                        ];

                        public {{E}}Repository(DatabaseContext context, IMapper mapper) : base(context, mapper)
                        {
                        }

                        protected override IReadOnlyCollection<string> SortableProperties => Sortable;

                        public override IQueryable<{{E}}> Filter(IQueryable<{{E}}> queryableSet, {{E}}FilterDto filter)
                        {
                            if (!string.IsNullOrWhiteSpace(filter.Text))
                            {
                                var pattern = filter.Text.Trim().ToContainsLikePattern();
                                queryableSet = queryableSet.Where(x => EF.Functions.ILike(x.{{display.Name}}, pattern, LikePatterns.EscapeCharacter));
                            }

                            return base.Filter(queryableSet, filter);
                        }
                    }
                }
                """;
        }

        private string CreateService()
        {
            var repository = _entity.CamelName + "Repository";
            return $$"""
                using System.Threading;
                using System.Threading.Tasks;
                using {{P}}.Middleware.Attributes;
                using {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}};
                using {{P}}.Middleware.Entities.{{A}};
                using {{P}}.Middleware.FilterDtos.{{A}};
                using {{P}}.Middleware.System;
                using {{P}}.Storage.Repositories.{{A}};

                namespace {{P}}.Business.Services.{{A}}
                {
                    public interface I{{E}}Service
                    {
                        Task<Get{{E}}ForViewDto> GetAsync({{K}} id, CancellationToken cancellationToken = default);

                        Task<PaginatedResult<Get{{E}}ForViewDto>> GetListAsync({{E}}FilterDto filterDto, CancellationToken cancellationToken = default);

                        Task<{{E}}Dto> CreateOrUpdateAsync(CreateOrUpdate{{E}}Dto dto, CancellationToken cancellationToken = default);

                        Task DeleteAsync({{K}} id, CancellationToken cancellationToken = default);
                    }

                    [ScopedDependency]
                    public class {{E}}Service : CrudService<{{K}}, {{E}}, {{E}}FilterDto, Get{{E}}ForViewDto, {{E}}Dto, CreateOrUpdate{{E}}Dto>, I{{E}}Service
                    {
                        public {{E}}Service(ServiceContext serviceContext, I{{E}}Repository {{repository}}) : base(serviceContext, {{repository}})
                        {
                        }
                    }
                }
                """;
        }

        private string CreateController()
        {
            var service = "_" + _entity.CamelName + "Service";
            var permission = _entity.PermissionName;
            return $$"""
                using System.Threading;
                using System.Threading.Tasks;
                using {{P}}.Business.Services.{{A}};
                using {{P}}.Middleware.Constants;
                using {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}};
                using {{P}}.Middleware.FilterDtos.{{A}};
                using {{P}}.Middleware.System;
                using {{P}}.WebAPI.Attributes;
                using Microsoft.AspNetCore.Mvc;

                namespace {{P}}.WebAPI.Controllers.{{A}}
                {
                    [Area(Areas.{{A}})]
                    [Route("[area]/[controller]/[action]")]
                    public class {{E}}Controller : AppController
                    {
                        private readonly I{{E}}Service {{service}};

                        public {{E}}Controller(I{{E}}Service {{_entity.CamelName}}Service)
                        {
                            {{service}} = {{_entity.CamelName}}Service;
                        }

                        [HttpGet]
                        [Route("{id}")]
                        [AppAuthorize(Permissions.{{permission}}Get)]
                        public async Task<Get{{E}}ForViewDto> Get({{K}} id, CancellationToken cancellationToken)
                        {
                            return await {{service}}.GetAsync(id, cancellationToken);
                        }

                        [HttpGet]
                        [AppAuthorize(Permissions.{{permission}}GetList)]
                        public async Task<PaginatedResult<Get{{E}}ForViewDto>> GetList({{E}}FilterDto filterDto, CancellationToken cancellationToken)
                        {
                            return await {{service}}.GetListAsync(filterDto, cancellationToken);
                        }

                        [HttpPost]
                        [AppAuthorize(Permissions.{{permission}}CreateOrUpdate)]
                        public async Task<{{E}}Dto> CreateOrUpdate([FromBody] CreateOrUpdate{{E}}Dto dto, CancellationToken cancellationToken)
                        {
                            return await {{service}}.CreateOrUpdateAsync(dto, cancellationToken);
                        }

                        [HttpPost]
                        [Route("{id}")]
                        [AppAuthorize(Permissions.{{permission}}Delete)]
                        public async Task Delete({{K}} id, CancellationToken cancellationToken)
                        {
                            await {{service}}.DeleteAsync(id, cancellationToken);
                        }
                    }
                }
                """;
        }

        private string CreateControllerTests()
        {
            var permission = _entity.PermissionName;
            var service = "_mocks." + E + "Service";
            return $$"""
                using System.Collections.Generic;
                using System.Threading.Tasks;
                using {{P}}.Middleware.Constants;
                using {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}};
                using {{P}}.Middleware.FilterDtos.{{A}};
                using {{P}}.Middleware.System;
                using {{P}}.Tests.Mocks.Components;
                using {{P}}.WebAPI.Controllers.{{A}};
                using Microsoft.VisualStudio.TestTools.UnitTesting;
                using NSubstitute;

                namespace {{P}}.Tests.WebAPI.Controllers.{{A}}
                {
                    [TestClass]
                    public sealed class {{E}}ControllerTests
                    {
                        private const {{K}} Id = 7;

                        private ControllerMocks _mocks;
                        private {{E}}Controller _controller;

                        [TestInitialize]
                        public void Initialize()
                        {
                            _mocks = new ControllerMocks();
                            _controller = _mocks.Create{{E}}Controller();
                        }

                        [TestMethod]
                        public void EveryActionIsCovered()
                        {
                            CollectionAssert.AreEquivalent(new List<string> { "Get", "GetList", "CreateOrUpdate", "Delete" }, MockControllerActions.GetActionNames<{{E}}Controller>());
                        }

                        [TestMethod]
                        [DataRow(nameof({{E}}Controller.Get), "GET", "{id}", Permissions.{{permission}}Get)]
                        [DataRow(nameof({{E}}Controller.GetList), "GET", null, Permissions.{{permission}}GetList)]
                        [DataRow(nameof({{E}}Controller.CreateOrUpdate), "POST", null, Permissions.{{permission}}CreateOrUpdate)]
                        [DataRow(nameof({{E}}Controller.Delete), "POST", "{id}", Permissions.{{permission}}Delete)]
                        public async Task EveryActionHasItsHttpMethodRouteAndPermission(string action, string httpMethod, string route, string permission)
                        {
                            Assert.AreEqual(httpMethod, MockControllerActions.GetHttpMethod<{{E}}Controller>(action));
                            Assert.AreEqual(route, MockControllerActions.GetRouteTemplate<{{E}}Controller>(action));
                            var isGrantedOnlyBy = await MockControllerActions.IsGrantedOnlyByAsync<{{E}}Controller>(action, permission);
                            Assert.IsTrue(isGrantedOnlyBy);
                        }

                        [TestMethod]
                        public async Task GetReturnsTheResultOfTheService()
                        {
                            var expected = new Get{{E}}ForViewDto();
                            {{service}}.GetAsync(Id, _mocks.CancellationToken).Returns(expected);

                            var result = await _controller.Get(Id, _mocks.CancellationToken);
                            Assert.AreSame(expected, result);
                        }

                        [TestMethod]
                        public async Task GetListReturnsTheResultOfTheService()
                        {
                            var filter = new {{E}}FilterDto();
                            var expected = new PaginatedResult<Get{{E}}ForViewDto>();
                            {{service}}.GetListAsync(filter, _mocks.CancellationToken).Returns(expected);

                            var result = await _controller.GetList(filter, _mocks.CancellationToken);
                            Assert.AreSame(expected, result);
                        }

                        [TestMethod]
                        public async Task CreateOrUpdateReturnsTheResultOfTheService()
                        {
                            var dto = new CreateOrUpdate{{E}}Dto();
                            var expected = new {{E}}Dto();
                            {{service}}.CreateOrUpdateAsync(dto, _mocks.CancellationToken).Returns(expected);

                            var result = await _controller.CreateOrUpdate(dto, _mocks.CancellationToken);
                            Assert.AreSame(expected, result);
                        }

                        [TestMethod]
                        public async Task DeleteCallsTheService()
                        {
                            await _controller.Delete(Id, _mocks.CancellationToken);

                            await {{service}}.Received(1).DeleteAsync(Id, _mocks.CancellationToken);
                        }
                    }
                }
                """;
        }

        private void AddArea()
        {
            var file = SourceFile.Read(ProjectPath("Middleware", "Constants", "Areas.cs"));
            if (file.Contains($"public const string {A} = "))
            {
                return;
            }

            file.InsertBefore("\n    }\n}", $"\n        public const string {A} = \"{A}\";", true);
            file.Save();
        }

        private void AddController()
        {
            var file = SourceFile.Read(ProjectPath("Middleware", "Constants", "Controllers.cs"));
            file.InsertBefore("\n    }\n}", $"\n        public const string {E} = \"{E}\";", true);
            file.Save();
        }

        private void AddPermissions()
        {
            var file = SourceFile.Read(ProjectPath("Middleware", "Constants", "Permissions.cs"));
            var permission = _entity.PermissionName;
            var prefix = "{Areas." + A + "}.{Controllers." + E + "}";
            var lineList = new List<string>
            {
                string.Empty,
                string.Empty,
                $"        #region {E}",
                string.Empty,
                "        public const string " + permission + " = $\"" + prefix + "\";"
            };
            foreach (var action in EntityDefinition.CrudActions)
            {
                lineList.Add("        public const string " + permission + action + " = $\"" + prefix + ".{Actions." + action + "}\";");
            }

            lineList.Add(string.Empty);
            lineList.Add("        #endregion");
            file.InsertBefore("\n    }\n}", string.Join("\n", lineList), true);
            file.Save();
        }

        private void AddRealtimeGroup()
        {
            var file = SourceFile.Read(ProjectPath("Middleware", "Constants", "Realtime.cs"));
            var start = file.Content.IndexOf("IReadOnlyDictionary<string, string> Permissions", System.StringComparison.Ordinal);
            var index = start < 0 ? -1 : file.Content.IndexOf("\n            };", start, System.StringComparison.Ordinal);
            if (index < 0)
            {
                throw new Commands.CommandException("Realtime.cs does not have the expected group permission dictionary, so it could not be changed.");
            }

            var previous = file.Content[..index].TrimEnd();
            var separator = previous.EndsWith('{') || previous.EndsWith(',') ? string.Empty : ",";
            file.Content = previous + separator + $"\n                {{ Entity(nameof({E})), Constants.Permissions.{_entity.PermissionName}GetList }}" + file.Content[index..];
            file.AddUsing($"{P}.Middleware.Entities.{A}");
            file.Save();
        }

        private void AddDbSet()
        {
            var file = SourceFile.Read(ProjectPath("Storage", "DatabaseContext.cs"));
            file.InsertAfterLastLineContaining("public DbSet<", $"        public DbSet<{E}> {_entity.Plural} {{ get; set; }}");
            file.AddUsing($"{P}.Middleware.Entities.{A}");
            file.Save();
        }

        private void AddMappings(System.Action<string, string> writeFile)
        {
            var maps = $$"""
                            CreateMap<{{E}}, {{E}}Dto>();
                            CreateMap<CreateOrUpdate{{E}}Dto, {{E}}>(MemberValidation.Source);
                            CreateMap<{{E}}, Get{{E}}ForViewDto>()
                                .ForMember(d => d.{{E}}, s => s)
                                .ForAuditors();
                """;
            var profilePath = ProjectPath("Middleware", "Mapping", "Profiles", A + "MappingProfile.cs");
            if (!File.Exists(profilePath))
            {
                writeFile(profilePath, $$"""
                    using {{P}}.Middleware.Dtos.{{A}}.{{_entity.Plural}};
                    using {{P}}.Middleware.Entities.{{A}};

                    namespace {{P}}.Middleware.Mapping.Profiles
                    {
                        public sealed class {{A}}MappingProfile : MappingProfile
                        {
                            public {{A}}MappingProfile()
                            {
                    {{maps}}
                            }
                        }
                    }
                    """);
                return;
            }

            var file = SourceFile.Read(profilePath);
            file.InsertBefore("\n        }\n    }\n}", "\n\n" + maps, true);
            file.AddUsing($"{P}.Middleware.Dtos.{A}.{_entity.Plural}");
            file.AddUsing($"{P}.Middleware.Entities.{A}");
            file.Save();
        }

        private void AddControllerMocks()
        {
            var file = SourceFile.Read(ProjectPath("Tests", "Mocks", "Components", "ControllerMocks.cs"));
            file.InsertAfterLastLineContaining("Service { get; } = Substitute.For<I", $"        public I{E}Service {E}Service {{ get; }} = Substitute.For<I{E}Service>();");
            file.InsertBefore("\n    }\n}", $"\n\n        public {E}Controller Create{E}Controller() => new({E}Service);", true);
            file.AddUsing($"{P}.Business.Services.{A}");
            file.AddUsing($"{P}.WebAPI.Controllers.{A}");
            file.Save();
        }
    }
}