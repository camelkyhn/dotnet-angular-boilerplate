using System;
using System.Collections.Generic;
using System.Linq;
using Boilerplate.Middleware.Mapping;
using Boilerplate.Middleware.Web;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Boilerplate.Tests.Middleware.Mapping
{
    [TestClass]
    public sealed class MapperTests
    {
        private static readonly MapperConfiguration Configuration = MapperConfiguration.FromProfiles(new TestProfile());

        private readonly Mapper _mapper = new(Configuration, new AppSession { UserId = 7 });

        [TestMethod]
        public void MapCopiesThePropertiesWithTheSameNameAndConvertsNullableValues()
        {
            var target = _mapper.Map<FlatTarget>(new FlatSource { Id = 3, Name = "Turkey", CountryId = 226, StateId = 34 });

            Assert.AreEqual(3, target.Id);
            Assert.AreEqual("Turkey", target.Name);
            Assert.AreEqual((short)226, target.CountryId);
            Assert.AreEqual(34, target.StateId);
        }

        [TestMethod]
        public void MapUsesTheDefaultOfAnEmptyNullableValueForANewObject()
        {
            Assert.AreEqual((short)0, _mapper.Map<FlatTarget>(new FlatSource { CountryId = null }).CountryId);
        }

        [TestMethod]
        public void MapIntoAnExistingObjectKeepsTheValueOfAnEmptyNullableSource()
        {
            var target = _mapper.Map(new FlatSource { Id = 3, Name = "Narnia", CountryId = null, StateId = null }, new FlatTarget { CountryId = 80, StateId = 5, Untouched = "kept" });

            Assert.AreEqual("Narnia", target.Name);
            Assert.AreEqual((short)80, target.CountryId);
            Assert.IsNull(target.StateId);
            Assert.AreEqual("kept", target.Untouched);
        }

        [TestMethod]
        public void MapUsesTheConfiguredMembersNestedMapsCollectionsAndTheContext()
        {
            var owner = new Owner { Id = 7, FirstName = "Mira", LastName = "Member" };
            var source = new Order { Id = 1, Owner = owner, CreatorId = 7, Lines = [new Line { Name = "Sword" }, new Line { Name = "Shield" }] };

            var view = _mapper.Map<OrderView>(source);

            Assert.AreEqual(1, view.Order.Id);
            Assert.AreEqual("Mira Member", view.OwnerName);
            Assert.AreEqual(7, view.Owner.Id);
            CollectionAssert.AreEqual(new List<string> { "Sword", "Shield" }, view.Lines.Select(x => x.Name).ToList());
            Assert.IsTrue(view.IsMine);
        }

        [TestMethod]
        public void MapReturnsNullForAMissingNestedObjectOrCollection()
        {
            var view = _mapper.Map<OrderView>(new Order { Id = 1, Owner = null, Lines = null });

            Assert.IsNull(view.Owner);
            Assert.IsNull(view.Lines);
            Assert.IsFalse(view.IsMine);
        }

        [TestMethod]
        public void TheProjectionIsAnExpressionWhichGivesTheSameResult()
        {
            var orders = new List<Order> { new() { Id = 2, Owner = new Owner { Id = 9, FirstName = "Aragorn", LastName = "Elessar" }, CreatorId = 9, Lines = [] } }.AsQueryable();

            var view = _mapper.ProjectTo<Order, OrderView>(orders).Single();

            Assert.AreEqual("Aragorn Elessar", view.OwnerName);
            Assert.IsFalse(view.IsMine);
            Assert.IsEmpty(view.Lines);
        }

        [TestMethod]
        public void MapListMapsEverySource()
        {
            var targets = _mapper.MapList<FlatTarget>([new FlatSource { Id = 1 }, new FlatSource { Id = 2 }]);

            CollectionAssert.AreEqual(new List<int> { 1, 2 }, targets.Select(x => x.Id).ToList());
        }

        [TestMethod]
        public void MapFailsForAMissingMapping()
        {
            Assert.ThrowsExactly<InvalidOperationException>(() => _mapper.Map<Order>(new FlatSource()));
        }

        [TestMethod]
        public void AnUnmappedDestinationMemberMakesTheConfigurationInvalid()
        {
            var exception = Assert.ThrowsExactly<MappingConfigurationException>(() => MapperConfiguration.FromProfiles(new UnmappedDestinationProfile()));

            StringAssert.Contains(exception.Message, "does not map FlatTarget.Untouched");
        }

        [TestMethod]
        public void AnUnusedSourceMemberMakesASourceValidatedConfigurationInvalid()
        {
            var exception = Assert.ThrowsExactly<MappingConfigurationException>(() => MapperConfiguration.FromProfiles(new UnusedSourceProfile()));

            StringAssert.Contains(exception.Message, "does not use ExtraSource.Extra");
        }

        [TestMethod]
        public void AnIncompatibleTypeMakesTheConfigurationInvalid()
        {
            var exception = Assert.ThrowsExactly<MappingConfigurationException>(() => MapperConfiguration.FromProfiles(new IncompatibleProfile()));

            StringAssert.Contains(exception.Message, "Int64 can not be converted to Int32");
        }

        [TestMethod]
        public void ADuplicatedMappingMakesTheConfigurationInvalid()
        {
            var exception = Assert.ThrowsExactly<MappingConfigurationException>(() => MapperConfiguration.FromProfiles(new TestProfile(), new TestProfile()));

            StringAssert.Contains(exception.Message, "is defined more than once");
        }

        [TestMethod]
        public void AMemberSelectorMustSelectAPropertyDirectly()
        {
            Assert.ThrowsExactly<ArgumentException>(() => MapperConfiguration.FromProfiles(new InvalidSelectorProfile()));
        }

        private sealed class TestProfile : MappingProfile
        {
            public TestProfile()
            {
                CreateMap<FlatSource, FlatTarget>(MemberValidation.Source);
                CreateMap<Owner, OwnerView>();
                CreateMap<Line, LineView>();
                CreateMap<Order, OrderSummary>();
                CreateMap<Order, OrderView>()
                    .ForMember(d => d.Order, s => s)
                    .ForMember(d => d.OwnerName, s => s.Owner != null ? s.Owner.FirstName + " " + s.Owner.LastName : null)
                    .ForMember(d => d.IsMine, (s, context) => s.CreatorId != null && s.CreatorId == context.CurrentUserId);
            }
        }

        private sealed class UnmappedDestinationProfile : MappingProfile
        {
            public UnmappedDestinationProfile()
            {
                CreateMap<FlatSource, FlatTarget>();
            }
        }

        private sealed class UnusedSourceProfile : MappingProfile
        {
            public UnusedSourceProfile()
            {
                CreateMap<ExtraSource, FlatTarget>(MemberValidation.Source);
            }
        }

        private sealed class IncompatibleProfile : MappingProfile
        {
            public IncompatibleProfile()
            {
                CreateMap<WideSource, NarrowTarget>();
            }
        }

        private sealed class InvalidSelectorProfile : MappingProfile
        {
            public InvalidSelectorProfile()
            {
                CreateMap<FlatSource, FlatTarget>().ForMember(d => d.Name.Length, s => s.Id);
            }
        }

        private sealed class FlatSource
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public short? CountryId { get; set; }
            public int? StateId { get; set; }
        }

        private sealed class ExtraSource
        {
            public int Id { get; set; }
            public string Extra { get; set; }
        }

        private sealed class FlatTarget
        {
            public int Id { get; set; }
            public string Name { get; set; }
            public short CountryId { get; set; }
            public int? StateId { get; set; }
            public string Untouched { get; set; }
        }

        private sealed class WideSource
        {
            public long Value { get; set; }
        }

        private sealed class NarrowTarget
        {
            public int Value { get; set; }
        }

        private sealed class Owner
        {
            public int Id { get; set; }
            public string FirstName { get; set; }
            public string LastName { get; set; }
        }

        private sealed class OwnerView
        {
            public int Id { get; set; }
            public string FirstName { get; set; }
        }

        private sealed class Line
        {
            public string Name { get; set; }
        }

        private sealed class LineView
        {
            public string Name { get; set; }
        }

        private sealed class Order
        {
            public int Id { get; set; }
            public int? CreatorId { get; set; }
            public Owner Owner { get; set; }
            public List<Line> Lines { get; set; }
        }

        private sealed class OrderSummary
        {
            public int Id { get; set; }
        }

        private sealed class OrderView
        {
            public OrderSummary Order { get; set; }
            public string OwnerName { get; set; }
            public OwnerView Owner { get; set; }
            public List<LineView> Lines { get; set; }
            public bool IsMine { get; set; }
        }
    }
}