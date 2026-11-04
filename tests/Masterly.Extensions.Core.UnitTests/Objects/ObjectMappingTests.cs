using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Dynamic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectMappingTests
{
    [Fact]
    public void MapTo_WhenPropertiesShareNames_ShouldCopyThem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Id.Should().Be(7);
        dto.Customer.Should().NotBeNull();
        dto.Customer!.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void MapTo_WhenNamesDifferOnlyInCase_ShouldStillCopyThem()
    {
        // Arrange
        object source = new { id = 5, NAME = "Ahmad" };

        // Act
        CustomerDto dto = source.MapTo<CustomerDto>();

        // Assert
        dto.Id.Should().Be("5");
        dto.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void MapTo_WhenTargetPropertyIsAString_ShouldConvertTheNumberInvariantly()
    {
        // Arrange
        using CultureScope culture = new CultureScope("de-DE");
        object source = new { Id = 12, Total = 1.5m };

        // Act
        OrderSummaryDto dto = source.MapTo<OrderSummaryDto>();

        // Assert
        dto.Id.Should().Be("12");
        dto.Total.Should().Be("1.5");
    }

    [Fact]
    public void MapTo_WhenSourceIsAString_ShouldConvertItToANumberAndAnEnum()
    {
        // Arrange
        object source = new { Id = "42", Status = "shipped" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.Should().Be(42);
        dto.Status.Should().Be(OrderStatus.Shipped);
    }

    [Fact]
    public void MapTo_WhenSourceIsAnEnum_ShouldConvertItToAString()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderSummaryDto dto = order.MapTo<OrderSummaryDto>();

        // Assert
        dto.Status.Should().Be("Paid");
    }

    [Fact]
    public void MapTo_WhenPropertyIsANestedObject_ShouldMapItToTheNestedDto()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Customer.Should().BeOfType<CustomerDto>();
        dto.Customer!.Id.Should().Be("3");
        dto.Customer.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void MapTo_WhenListMapsToAnArray_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Lines.Should().NotBeNull();
        dto.Lines!.Select(line => line.Product).Should().Equal("Pen", "Book");
        dto.Lines!.Select(line => line.Quantity).Should().Equal(2, 1);
    }

    [Fact]
    public void MapTo_WhenListMapsToAListOrEnumerable_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderListsDto dto = order.MapTo<OrderListsDto>();

        // Assert
        dto.Lines.Should().BeOfType<List<OrderLineDto>>();
        dto.Lines!.Select(line => line.Product).Should().Equal("Pen", "Book");
        dto.Tags.Should().NotBeNull();
        dto.Tags!.Should().Equal("gift", "urgent");
    }

    [Fact]
    public void MapTo_WhenTargetHasPropertiesWithoutMatch_ShouldLeaveThemAsInitialized()
    {
        // Arrange
        object source = new { Id = 1, Unrelated = "ignored" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.Should().Be(1);
        dto.Note.Should().Be("default note");
    }

    [Fact]
    public void MapTo_WhenTargetPropertyIsReadOnly_ShouldIgnoreIt()
    {
        // Arrange
        object source = new { Id = 9, Computed = "from source" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.Should().Be(9);
        dto.Computed.Should().Be("computed");
    }

    [Fact]
    public void MapTo_WhenNestedObjectIsNull_ShouldSetNull()
    {
        // Arrange
        Order order = CreateOrder();
        order.Customer = null;

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Customer.Should().BeNull();
    }

    [Fact]
    public void MapTo_WhenValueCannotBeConverted_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = "not a number" };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Id'*");
    }

    [Fact]
    public void MapTo_WhenEnumNameIsUnknown_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Status = "Lost" };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Status'*");
    }

    [Fact]
    public void MapTo_WhenNestedTypeHasNoParameterlessConstructor_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        Action act = () => order.MapTo<OrderWithImmutableCustomerDto>();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*'Customer'*parameterless constructor*");
    }

    [Fact]
    public void MapTo_WhenGraphReferencesItself_ShouldReuseTheCopy()
    {
        // Arrange
        Node node = new Node { Name = "loop" };
        node.Next = node;

        // Act
        NodeDto dto = node.MapTo<NodeDto>();

        // Assert
        dto.Name.Should().Be("loop");
        dto.Next.Should().BeSameAs(dto);
    }

    [Fact]
    public void MapTo_WhenAcyclicChainIsDeeperThanSixteenLevels_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Node node = CreateChain(20);

        // Act
        Action act = () => node.MapTo<NodeDto>();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*deeper than 16*");
    }

    [Fact]
    public void MapTo_WhenGraphHasBackReferences_ShouldKeepItsShape()
    {
        // Arrange
        Employee boss = new Employee { Name = "boss" };
        Employee employee = new Employee { Name = "employee", Manager = boss };
        boss.Reports.Add(employee);

        // Act
        EmployeeDto dto = employee.MapTo<EmployeeDto>();

        // Assert
        dto.Manager.Should().NotBeSameAs(boss);
        dto.Manager!.Name.Should().Be("boss");
        dto.Manager.Reports.Should().ContainSingle();
        dto.Manager.Reports[0].Name.Should().Be("employee");
        dto.Manager.Reports[0].Manager.Should().BeSameAs(dto.Manager);
    }

    [Fact]
    public void MapTo_WhenSameTypeGraphHasBackReferences_ShouldPointBackToTheRootCopy()
    {
        // Arrange
        Employee boss = new Employee { Name = "boss" };
        Employee employee = new Employee { Name = "employee", Manager = boss };
        boss.Reports.Add(employee);

        // Act
        Employee copy = employee.MapTo<Employee>();

        // Assert
        copy.Should().NotBeSameAs(employee);
        copy.Manager.Should().NotBeSameAs(boss);
        copy.Manager!.Reports.Should().ContainSingle().Which.Should().BeSameAs(copy);
    }

    [Fact]
    public void MapTo_WhenOrderAndCustomerReferenceEachOther_ShouldMapWithoutThrowing()
    {
        // Arrange
        ShopCustomer customer = new ShopCustomer { Name = "Ahmad" };
        ShopOrder order = new ShopOrder { Number = 1, Customer = customer };
        customer.Orders.Add(order);

        // Act
        ShopOrderDto dto = order.MapTo<ShopOrderDto>();

        // Assert
        dto.Customer.Should().NotBeSameAs(customer);
        dto.Customer!.Name.Should().Be("Ahmad");
        dto.Customer.Orders.Should().ContainSingle().Which.Customer.Should().BeSameAs(dto.Customer);
    }

    [Fact]
    public void MapTo_WhenNestedObjectReferencesItself_ShouldReuseTheCopy()
    {
        // Arrange
        Loop loop = new Loop { Name = "loop" };
        loop.Self = loop;
        object source = new { Self = loop };

        // Act
        LoopHolder holder = source.MapTo<LoopHolder>();

        // Assert
        holder.Self.Should().NotBeSameAs(loop);
        holder.Self!.Name.Should().Be("loop");
        holder.Self.Self.Should().BeSameAs(holder.Self);
    }

    [Fact]
    public void UpdateFrom_WhenBothGraphsReferenceThemselves_ShouldNotRecurseForever()
    {
        // Arrange
        Loop target = new Loop { Name = "target" };
        target.Self = target;
        Loop source = new Loop { Name = "source" };
        source.Self = source;

        // Act
        target.UpdateFrom(source);

        // Assert
        target.Name.Should().Be("source");
        target.Self.Should().BeSameAs(target);
    }

    [Fact]
    public void MapTo_WhenChainIsShallow_ShouldMapEveryLevel()
    {
        // Arrange
        Node node = new Node { Name = "first", Next = new Node { Name = "second" } };

        // Act
        NodeDto dto = node.MapTo<NodeDto>();

        // Assert
        dto.Name.Should().Be("first");
        dto.Next!.Name.Should().Be("second");
        dto.Next.Next.Should().BeNull();
    }

    [Fact]
    public void MapTo_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Order order = null!;

        // Act
        Action act = () => order.MapTo<OrderDto>();

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void UpdateFrom_WhenSourceHasNullValues_ShouldSkipThemByDefault()
    {
        // Arrange
        Customer customer = new Customer { Id = 3, Name = "Ahmad", Email = "old@example.com" };
        CustomerPatch patch = new CustomerPatch { Email = "new@example.com" };

        // Act
        customer.UpdateFrom(patch);

        // Assert
        customer.Name.Should().Be("Ahmad");
        customer.Email.Should().Be("new@example.com");
    }

    [Fact]
    public void UpdateFrom_WhenNullValuesAreNotIgnored_ShouldCopyThem()
    {
        // Arrange
        Customer customer = new Customer { Id = 3, Name = "Ahmad", Email = "old@example.com" };
        CustomerPatch patch = new CustomerPatch { Email = "new@example.com" };

        // Act
        customer.UpdateFrom(patch, ignoreNullValues: false);

        // Assert
        customer.Name.Should().BeNull();
        customer.Email.Should().Be("new@example.com");
    }

    [Fact]
    public void UpdateFrom_WhenCalled_ShouldReturnTheSameTarget()
    {
        // Arrange
        Customer customer = new Customer { Id = 3 };
        CustomerPatch patch = new CustomerPatch { Name = "Ahmad" };

        // Act
        Customer result = customer.UpdateFrom(patch);

        // Assert
        result.Should().BeSameAs(customer);
    }

    [Fact]
    public void UpdateFrom_WhenTypesDiffer_ShouldConvertTheValues()
    {
        // Arrange
        Customer customer = new Customer { Id = 3 };
        object patch = new { Id = "8", Name = 123 };

        // Act
        customer.UpdateFrom(patch);

        // Assert
        customer.Id.Should().Be(8);
        customer.Name.Should().Be("123");
    }

    [Fact]
    public void UpdateFrom_WhenValueCannotBeConverted_ShouldThrowInvalidCastException()
    {
        // Arrange
        Customer customer = new Customer { Id = 3 };
        object patch = new { Id = "eight" };

        // Act
        Action act = () => customer.UpdateFrom(patch);

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Id'*");
    }

    [Fact]
    public void UpdateFrom_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer customer = null!;

        // Act
        Action act = () => customer.UpdateFrom(new CustomerPatch());

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("target");
    }

    [Fact]
    public void UpdateFrom_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer customer = new Customer();

        // Act
        Action act = () => customer.UpdateFrom(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("source");
    }

    [Fact]
    public void MapTo_WhenTargetSetterIsPrivate_ShouldNotWriteIt()
    {
        // Arrange
        object source = new { Id = 999, IsAdmin = true, Name = "Ahmad" };

        // Act
        Account account = source.MapTo<Account>();

        // Assert
        account.Id.Should().Be(0);
        account.IsAdmin.Should().BeFalse();
        account.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenTargetSetterIsPrivate_ShouldNotWriteIt()
    {
        // Arrange
        Account account = new Account { Name = "Ahmad" };
        object patch = new { Id = 999, IsAdmin = true, Name = "Omar" };

        // Act
        account.UpdateFrom(patch);

        // Assert
        account.Id.Should().Be(0);
        account.IsAdmin.Should().BeFalse();
        account.Name.Should().Be("Omar");
    }

    [Fact]
    public void UpdateFrom_WhenTargetPropertyIsInitOnly_ShouldNotWriteIt()
    {
        // Arrange
        Member member = new Member { Role = "user" };
        object patch = new { Role = "admin", Name = "Ahmad" };

        // Act
        member.UpdateFrom(patch);

        // Assert
        member.Role.Should().Be("user");
        member.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenNullablePatchPropertiesAreNotSent_ShouldKeepTheTargetValues()
    {
        // Arrange
        Profile profile = new Profile { Name = "Alice", IsLocked = true, Age = 30 };
        ProfilePatch patch = new ProfilePatch { Name = "Alice2" };

        // Act
        profile.UpdateFrom(patch);

        // Assert
        profile.Name.Should().Be("Alice2");
        profile.IsLocked.Should().BeTrue();
        profile.Age.Should().Be(30);
    }

    [Fact]
    public void UpdateFrom_WhenPatchPropertyIsANonNullableValueType_ShouldAlwaysCopyIt()
    {
        // Arrange
        Profile profile = new Profile { Name = "Alice", IsLocked = true, Age = 30 };
        object patch = new { Name = "Alice2", IsLocked = false };

        // Act
        profile.UpdateFrom(patch);

        // Assert
        profile.IsLocked.Should().BeFalse();
        profile.Age.Should().Be(30);
    }

    [Fact]
    public void UpdateFrom_WhenNestedObjectExists_ShouldUpdateItInPlace()
    {
        // Arrange
        Address address = new Address { City = "Amman", Street = "Main" };
        Person person = new Person { Name = "Ahmad", Address = address };
        object patch = new { Address = new { City = "Irbid" } };

        // Act
        person.UpdateFrom(patch);

        // Assert
        person.Address.Should().BeSameAs(address);
        person.Address!.City.Should().Be("Irbid");
        person.Address.Street.Should().Be("Main");
        person.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenNestedObjectIsNull_ShouldCreateIt()
    {
        // Arrange
        Person person = new Person { Name = "Ahmad" };
        object patch = new { Address = new { City = "Irbid" } };

        // Act
        person.UpdateFrom(patch);

        // Assert
        person.Address.Should().NotBeNull();
        person.Address!.City.Should().Be("Irbid");
        person.Address.Street.Should().BeNull();
    }

    [Fact]
    public void UpdateFrom_WhenNullValuesAreNotIgnored_ShouldReplaceTheNestedObject()
    {
        // Arrange
        Address address = new Address { City = "Amman", Street = "Main" };
        Person person = new Person { Name = "Ahmad", Address = address };
        object patch = new { Address = new { City = "Irbid" } };

        // Act
        person.UpdateFrom(patch, ignoreNullValues: false);

        // Assert
        person.Address.Should().NotBeSameAs(address);
        person.Address!.City.Should().Be("Irbid");
        person.Address.Street.Should().BeNull();
    }

    [Fact]
    public void UpdateFrom_WhenNestedStructExists_ShouldUpdateItInPlace()
    {
        // Arrange
        PointStructDto dto = new PointStructDto { P = new Point { X = 1, Y = 2 } };
        object patch = new { P = new { X = 5 } };

        // Act
        dto.UpdateFrom(patch);

        // Assert
        dto.P.X.Should().Be(5);
        dto.P.Y.Should().Be(2);
    }

    [Fact]
    public void MapTo_WhenListTypeMatches_ShouldCreateANewList()
    {
        // Arrange
        Person person = new Person { Tags = new List<string> { "t1" } };

        // Act
        Person copy = person.MapTo<Person>();

        // Assert
        copy.Tags.Should().NotBeSameAs(person.Tags);
        copy.Tags.Should().Equal("t1");
    }

    [Fact]
    public void MapTo_WhenNestedObjectTypeMatches_ShouldCreateANewInstance()
    {
        // Arrange
        Person person = new Person { Address = new Address { City = "Amman", Street = "Main" } };

        // Act
        Person copy = person.MapTo<Person>();

        // Assert
        copy.Address.Should().NotBeSameAs(person.Address);
        copy.Address!.City.Should().Be("Amman");
        copy.Address.Street.Should().Be("Main");
    }

    [Fact]
    public void MapTo_WhenNestedObjectHasInitProperties_ShouldCopyItIntoANewInstance()
    {
        // Arrange
        FrozenHolder holder = new FrozenHolder { Value = new Frozen { Code = "A1" } };

        // Act
        FrozenHolder copy = holder.MapTo<FrozenHolder>();

        // Assert
        copy.Value.Should().NotBeSameAs(holder.Value);
        copy.Value!.Code.Should().Be("A1");
    }

    [Fact]
    public void MapTo_WhenNestedObjectHasPrivateSetters_ShouldKeepTheReference()
    {
        // Arrange
        AccountHolder holder = new AccountHolder { Account = new Account { Name = "Ahmad" } };

        // Act
        AccountHolder copy = holder.MapTo<AccountHolder>();

        // Assert
        copy.Account.Should().BeSameAs(holder.Account);
    }

    [Fact]
    public void MapTo_WhenNestedObjectKeepsStateInAPrivateField_ShouldKeepTheReference()
    {
        // Arrange
        Wallet wallet = new Wallet { Owner = "Ahmad" };
        wallet.Deposit(100m);
        WalletHolder holder = new WalletHolder { Wallet = wallet };

        // Act
        WalletHolder copy = holder.MapTo<WalletHolder>();

        // Assert
        copy.Wallet.Should().BeSameAs(wallet);
        copy.Wallet!.Balance.Should().Be(100m);
    }

    [Fact]
    public void MapTo_WhenPropertyIsAJsonObject_ShouldAssignTheReference()
    {
        // Arrange
        JsonHolder holder = new JsonHolder { Meta = new JsonObject { ["a"] = 1 } };

        // Act
        JsonHolder copy = holder.MapTo<JsonHolder>();

        // Assert
        copy.Meta.Should().BeSameAs(holder.Meta);
        copy.Meta!.ToJsonString().Should().Be("{\"a\":1}");
    }

    [Fact]
    public void MapTo_WhenObjectPropertyHoldsAnExpandoObject_ShouldAssignTheReference()
    {
        // Arrange
        ExpandoObject payload = new ExpandoObject();
        PayloadHolder holder = new PayloadHolder { Payload = payload };

        // Act
        PayloadHolder copy = holder.MapTo<PayloadHolder>();

        // Assert
        copy.Payload.Should().BeSameAs(payload);
    }

    [Fact]
    public void MapTo_WhenPropertyIsAQueue_ShouldAssignTheReference()
    {
        // Arrange
        QueueHolder holder = new QueueHolder { Queue = new Queue<int>(new[] { 1, 2 }) };

        // Act
        QueueHolder copy = holder.MapTo<QueueHolder>();

        // Assert
        copy.Queue.Should().BeSameAs(holder.Queue);
    }

    [Fact]
    public void MapTo_WhenSourceIsEnumerableButDestinationIsNot_ShouldMapItsProperties()
    {
        // Arrange
        Basket basket = new Basket { CustomerId = 7 };

        // Act
        BasketDto dto = basket.MapTo<BasketDto>();

        // Assert
        dto.CustomerId.Should().Be(7);
    }

    [Fact]
    public void MapTo_WhenNestedEnumerableMapsToAnObjectProperty_ShouldMapItsProperties()
    {
        // Arrange
        BasketHolder holder = new BasketHolder { Basket = new Basket { CustomerId = 7 } };

        // Act
        BasketHolderDto dto = holder.MapTo<BasketHolderDto>();

        // Assert
        dto.Basket!.CustomerId.Should().Be(7);
    }

    [Fact]
    public void MapTo_WhenTargetIsARecordWithInitProperties_ShouldFillThem()
    {
        // Arrange
        object source = new { Name = "Ahmad", Age = 3 };

        // Act
        InitRecord record = source.MapTo<InitRecord>();

        // Assert
        record.Name.Should().Be("Ahmad");
        record.Age.Should().Be(3);
    }

    [Fact]
    public void MapTo_WhenTargetPropertyIsInitOnly_ShouldWriteIt()
    {
        // Arrange
        object source = new { Role = "admin", Name = "Ahmad" };

        // Act
        Member member = source.MapTo<Member>();

        // Assert
        member.Role.Should().Be("admin");
        member.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenExistingNestedObjectHasInitProperties_ShouldNotWriteThem()
    {
        // Arrange
        Member member = new Member { Role = "user" };
        MemberHolder holder = new MemberHolder { Member = member };
        object patch = new { Member = new { Role = "admin", Name = "Ahmad" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Member.Should().BeSameAs(member);
        member.Role.Should().Be("user");
        member.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenNestedObjectIsCreatedByTheMapping_ShouldWriteItsInitProperties()
    {
        // Arrange
        MemberHolder holder = new MemberHolder();
        object patch = new { Member = new { Role = "admin" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Member!.Role.Should().Be("admin");
    }

    [Fact]
    public void UpdateFrom_WhenNestedSourceHasAnotherRuntimeType_ShouldReplaceTheExistingObject()
    {
        // Arrange
        AnimalHolder holder = new AnimalHolder { Pet = new Dog { Name = "rex", Breed = "lab" } };
        AnimalHolder patch = new AnimalHolder { Pet = new Cat { Name = "tom", Lives = 9 } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Pet.Should().BeOfType<Cat>().Which.Lives.Should().Be(9);
        holder.Pet!.Name.Should().Be("tom");
        holder.Pet.Should().NotBeSameAs(patch.Pet);
    }

    [Fact]
    public void UpdateFrom_WhenNestedSourceHasTheSameRuntimeType_ShouldUpdateTheExistingObjectInPlace()
    {
        // Arrange
        Dog dog = new Dog { Name = "rex", Breed = "lab" };
        AnimalHolder holder = new AnimalHolder { Pet = dog };
        AnimalHolder patch = new AnimalHolder { Pet = new Dog { Name = "max" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Pet.Should().BeSameAs(dog);
        dog.Name.Should().Be("max");
        dog.Breed.Should().Be("lab");
    }

    [Fact]
    public void MapTo_WhenTargetIsAHashSetOfAnotherElementType_ShouldMapEveryItem()
    {
        // Arrange
        object source = new { Values = new List<int> { 1, 2, 3 } };

        // Act
        HashSetDto dto = source.MapTo<HashSetDto>();

        // Assert
        dto.Values.Should().BeEquivalentTo(new long[] { 1, 2, 3 });
    }

    [Fact]
    public void MapTo_WhenTargetsAreOtherCollectionTypes_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderCollectionsDto dto = order.MapTo<OrderCollectionsDto>();

        // Assert
        dto.Lines.Should().BeOfType<ObservableCollection<OrderLineDto>>();
        dto.Lines!.Select(line => line.Product).Should().Equal("Pen", "Book");
        dto.Tags.Should().BeOfType<Collection<string>>();
        dto.Tags.Should().Equal("gift", "urgent");
    }

    [Fact]
    public void MapTo_WhenTargetsAreALinkedListAndASet_ShouldMapEveryItem()
    {
        // Arrange
        object source = new { Lines = new List<string> { "a", "b" }, Tags = new[] { "x", "y" } };

        // Act
        LinkedSetDto dto = source.MapTo<LinkedSetDto>();

        // Assert
        dto.Lines.Should().Equal("a", "b");
        dto.Tags.Should().BeOfType<HashSet<string>>();
        dto.Tags.Should().BeEquivalentTo(new[] { "x", "y" });
    }

    [Fact]
    public void MapTo_WhenCollectionTargetCannotBeCreated_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Values = new List<int> { 1 } };

        // Act
        Action act = () => source.MapTo<ReadOnlyCollectionDto>();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*'Values'*");
    }

    [Fact]
    public void MapTo_WhenDictionaryTypeMatches_ShouldCopyItIntoANewDictionaryWithTheSameComparer()
    {
        // Arrange
        Dictionary<string, int> scores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["a"] = 1 };
        object source = new { Scores = scores };

        // Act
        ScoresDto dto = source.MapTo<ScoresDto>();

        // Assert
        dto.Scores.Should().NotBeSameAs(scores);
        dto.Scores.Should().BeEquivalentTo(scores);
        dto.Scores!.Comparer.Should().BeSameAs(StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void MapTo_WhenDictionaryTypeDiffers_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Scores = new Dictionary<string, int> { ["a"] = 1 } };

        // Act
        Action act = () => source.MapTo<LongScoresDto>();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*'Scores'*");
    }

    [Fact]
    public void MapTo_WhenTreeIsDeeperThanEightLevelsWithoutACycle_ShouldMapEveryLevel()
    {
        // Arrange
        TreeNode tree = CreateTree(12);

        // Act
        TreeNodeDto dto = tree.MapTo<TreeNodeDto>();

        // Assert
        CountLevels(dto).Should().Be(12);
    }

    [Fact]
    public void MapTo_WhenTargetIsAStruct_ShouldCreateAndFillIt()
    {
        // Arrange
        PointSource source = new PointSource { P = new PointClass { X = 3, Y = 4 } };

        // Act
        PointStructDto dto = source.MapTo<PointStructDto>();

        // Assert
        dto.P.X.Should().Be(3);
        dto.P.Y.Should().Be(4);
    }

    [Fact]
    public void MapTo_WhenTargetIsANullableStruct_ShouldCreateAndFillIt()
    {
        // Arrange
        PointSource source = new PointSource { P = new PointClass { X = 3, Y = 4 } };

        // Act
        NullablePointDto dto = source.MapTo<NullablePointDto>();

        // Assert
        dto.P.Should().Be(new Point { X = 3, Y = 4 });
    }

    [Fact]
    public void MapTo_WhenNullItemMapsToAValueTypeElement_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Values = new List<int?> { 1, null } };

        // Act
        Action act = () => source.MapTo<IntArrayDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Values'*");
    }

    [Fact]
    public void MapTo_WhenCollectionMapsToAStringProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Status = new List<string> { "a" } };

        // Act
        Action act = () => source.MapTo<OrderSummaryDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Status'*");
    }

    [Fact]
    public void MapTo_WhenObjectMapsToAStringProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = new Customer { Id = 1 } };

        // Act
        Action act = () => source.MapTo<OrderSummaryDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Id'*");
    }

    [Fact]
    public void MapTo_WhenObjectMapsToACollectionProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Tags = new Customer { Id = 1 } };

        // Act
        Action act = () => source.MapTo<OrderListsDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Tags'*");
    }

    [Fact]
    public void MapTo_WhenNullMapsToANonNullableValueType_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = (int?)null };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Id'*");
    }

    [Fact]
    public void UpdateFrom_WhenNullIsCopiedToANonNullableValueType_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        Profile profile = new Profile { Age = 30 };
        object patch = new { Age = (int?)null };

        // Act
        Action act = () => profile.UpdateFrom(patch, ignoreNullValues: false);

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Age'*");
    }

    [Fact]
    public void MapTo_WhenTargetHidesABaseProperty_ShouldWriteTheMostDerivedProperty()
    {
        // Arrange
        object source = new { Id = "x", Name = "Ahmad" };

        // Act
        DerivedEntity entity = source.MapTo<DerivedEntity>();

        // Assert
        entity.Id.Should().Be("x");
        entity.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void UpdateFrom_WhenTargetHidesABaseProperty_ShouldNotThrow()
    {
        // Arrange
        DerivedEntity entity = new DerivedEntity();
        object patch = new { Name = "Ahmad" };

        // Act
        entity.UpdateFrom(patch);

        // Assert
        entity.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void MapTo_WhenSourceHidesABaseProperty_ShouldReadTheMostDerivedProperty()
    {
        // Arrange
        DerivedEntity entity = new DerivedEntity { Id = "abc", Name = "Ahmad" };

        // Act
        CustomerDto dto = entity.MapTo<CustomerDto>();

        // Assert
        dto.Id.Should().Be("abc");
        dto.Name.Should().Be("Ahmad");
    }

    [Fact]
    public void MapTo_WhenTargetNamesDifferOnlyInCase_ShouldPreferTheExactCaseMatch()
    {
        // Arrange
        object source = new { NAME = "upper" };

        // Act
        CaseCollisionDto dto = source.MapTo<CaseCollisionDto>();

        // Assert
        dto.NAME.Should().Be("upper");
        dto.Name.Should().BeNull();
    }

    [Fact]
    public void MapTo_WhenSourceIsACollection_ShouldThrowArgumentException()
    {
        // Arrange
        List<Order> orders = new List<Order> { CreateOrder(), CreateOrder() };

        // Act
        Action act = () => orders.MapTo<List<OrderDto>>();

        // Assert
        act.Should().Throw<ArgumentException>().WithParameterName("source").WithMessage("*Select*");
    }

    [Fact]
    public void UpdateFrom_WhenExistingNestedObjectIsInitOnly_ShouldLeaveItUnchanged()
    {
        // Arrange
        Permission permission = new Permission { Role = "user", Scope = "read" };
        PermissionHolder holder = new PermissionHolder { Permission = permission };
        object patch = new { Permission = new { Role = "admin" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Permission.Should().BeSameAs(permission);
        permission.Role.Should().Be("user");
        permission.Scope.Should().Be("read");
    }

    [Fact]
    public void UpdateFrom_WhenExistingNestedRecordIsInitOnly_ShouldLeaveItUnchanged()
    {
        // Arrange
        InitRecord record = new InitRecord { Name = "a", Age = 1 };
        RecordHolder holder = new RecordHolder { Record = record };
        object patch = new { Record = new { Name = "b" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Record.Should().BeSameAs(record);
        record.Name.Should().Be("a");
        record.Age.Should().Be(1);
    }

    [Fact]
    public void UpdateFrom_WhenExistingInitOnlyObjectGetsACompleteValueOfTheSameType_ShouldReplaceItWithACopy()
    {
        // Arrange
        Frozen frozen = new Frozen { Code = "A1" };
        FrozenHolder holder = new FrozenHolder { Value = frozen };
        FrozenHolder patch = new FrozenHolder { Value = new Frozen { Code = "B2" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Value.Should().NotBeSameAs(frozen).And.NotBeSameAs(patch.Value);
        holder.Value!.Code.Should().Be("B2");
        frozen.Code.Should().Be("A1");
    }

    [Fact]
    public void UpdateFrom_WhenExistingRecordGetsACompleteValue_ShouldReplaceIt()
    {
        // Arrange
        Product product = new Product { Name = "a", Price = new Money(1, "USD") };
        Product patch = new Product { Name = "b", Price = new Money(9, "EUR") };

        // Act
        product.UpdateFrom(patch);

        // Assert
        product.Name.Should().Be("b");
        product.Price.Should().Be(new Money(9, "EUR"));
    }

    [Fact]
    public void UpdateFrom_WhenStructPropertyWasNeverSet_ShouldSetTheCompleteValue()
    {
        // Arrange
        CoordinatesHolder holder = new CoordinatesHolder();
        CoordinatesHolder patch = new CoordinatesHolder { Position = new Coordinates(1, 2) };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Position.Should().Be(new Coordinates(1, 2));
    }

    [Fact]
    public void UpdateFrom_WhenJsonElementPropertyWasNeverSet_ShouldSetTheElement()
    {
        // Arrange
        JsonElementHolder holder = new JsonElementHolder();
        using JsonDocument document = JsonDocument.Parse("{\"v\":2}");

        // Act
        holder.UpdateFrom(new { Meta = document.RootElement });

        // Assert
        holder.Meta.GetProperty("v").GetInt32().Should().Be(2);
    }

    [Fact]
    public void UpdateFrom_WhenJsonElementPropertyHasAValue_ShouldReplaceIt()
    {
        // Arrange
        using JsonDocument existing = JsonDocument.Parse("{\"v\":1}");
        using JsonDocument incoming = JsonDocument.Parse("{\"v\":2}");
        JsonElementHolder holder = new JsonElementHolder { Meta = existing.RootElement };

        // Act
        holder.UpdateFrom(new { Meta = incoming.RootElement });

        // Assert
        holder.Meta.GetProperty("v").GetInt32().Should().Be(2);
    }

    [Fact]
    public void UpdateFrom_WhenVersionPropertyGetsAnotherVersion_ShouldReplaceIt()
    {
        // Arrange
        Version existing = new Version(1, 0);
        VersionHolder holder = new VersionHolder { Version = existing };

        // Act
        holder.UpdateFrom(new VersionHolder { Version = new Version(2, 5) });

        // Assert
        holder.Version.Should().Be(new Version(2, 5));
        existing.Should().Be(new Version(1, 0));
    }

    [Fact]
    public void UpdateFrom_WhenObjectTypedPropertyHoldsAVersion_ShouldReplaceIt()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = new Version(1, 0) };

        // Act
        holder.UpdateFrom(new PayloadHolder { Payload = new Version(2, 5) });

        // Assert
        holder.Payload.Should().Be(new Version(2, 5));
    }

    [Fact]
    public void UpdateFrom_WhenValueTuplePropertyWasNeverSet_ShouldSetTheTuple()
    {
        // Arrange
        TupleHolder holder = new TupleHolder();

        // Act
        holder.UpdateFrom(new { Pair = (2, "b") });

        // Assert
        holder.Pair.Should().Be((2, "b"));
    }

    [Fact]
    public void UpdateFrom_WhenGetOnlyValueObjectGetsACompleteValue_ShouldReplaceIt()
    {
        // Arrange
        GradeHolder holder = new GradeHolder { Grade = new Grade(1) };
        GradeHolder patch = new GradeHolder { Grade = new Grade(7) };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Grade!.Value.Should().Be(7);
    }

    [Fact]
    public void UpdateFrom_WhenPatchDtoTargetsAnInitOnlyRecord_ShouldLeaveItUnchanged()
    {
        // Arrange
        InitRecord record = new InitRecord { Name = "a", Age = 1 };
        RecordHolder holder = new RecordHolder { Record = record };
        RecordPatchHolder patch = new RecordPatchHolder { Record = new InitRecordPatch { Name = "b" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Record.Should().BeSameAs(record);
        record.Name.Should().Be("a");
        record.Age.Should().Be(1);
    }

    [Fact]
    public void UpdateFrom_WhenCultureGetsACompleteValue_ShouldReplaceItWithoutChangingTheExistingCulture()
    {
        // Arrange
        CultureInfo existing = new CultureInfo("en-US");
        CultureHolder holder = new CultureHolder { Culture = existing };

        // Act
        holder.UpdateFrom(new { Culture = new CultureInfo("fr-FR") });

        // Assert
        holder.Culture!.Name.Should().Be("fr-FR");
        existing.Name.Should().Be("en-US");
        existing.NumberFormat.NumberDecimalSeparator.Should().Be(".");
    }

    [Fact]
    public void UpdateFrom_WhenReadOnlyCultureGetsACompleteValue_ShouldReplaceItWithoutThrowing()
    {
        // Arrange
        CultureHolder holder = new CultureHolder { Culture = CultureInfo.InvariantCulture };

        // Act
        holder.UpdateFrom(new { Culture = new CultureInfo("en-US") });

        // Assert
        holder.Culture!.Name.Should().Be("en-US");
    }

    [Fact]
    public void UpdateFrom_WhenPatchObjectTargetsACulture_ShouldLeaveItUnchanged()
    {
        // Arrange
        CultureInfo existing = new CultureInfo("en-US");
        CultureHolder holder = new CultureHolder { Culture = existing };
        object patch = new { Culture = new { NumberFormat = new { NumberDecimalSeparator = "," } } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Culture.Should().BeSameAs(existing);
        existing.NumberFormat.NumberDecimalSeparator.Should().Be(".");
    }

    [Fact]
    public void UpdateFrom_WhenIpAddressGetsACompleteValue_ShouldReplaceItWithoutThrowing()
    {
        // Arrange
        IPAddress existing = IPAddress.Parse("10.0.0.1");
        IpAddressHolder holder = new IpAddressHolder { Address = existing };

        // Act
        holder.UpdateFrom(new { Address = IPAddress.Parse("10.0.0.2") });

        // Assert
        holder.Address!.ToString().Should().Be("10.0.0.2");
        existing.ToString().Should().Be("10.0.0.1");
    }

    [Fact]
    public void UpdateFrom_WhenPatchObjectTargetsAnIpAddress_ShouldLeaveItUnchanged()
    {
        // Arrange
        IPAddress existing = IPAddress.Parse("10.0.0.1");
        IpAddressHolder holder = new IpAddressHolder { Address = existing };

        // Act
        Action act = () => holder.UpdateFrom(new { Address = new { ScopeId = 5L } });

        // Assert
        act.Should().NotThrow();
        holder.Address.Should().BeSameAs(existing);
        existing.ToString().Should().Be("10.0.0.1");
    }

    [Fact]
    public void UpdateFrom_WhenFrameworkSetterRejectsTheValue_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        NumberFormatInfo format = new NumberFormatInfo();

        // Act
        Action act = () => format.UpdateFrom(new { NumberDecimalSeparator = string.Empty });

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'NumberDecimalSeparator'*")
            .WithInnerException<ArgumentException>();
    }

    [Fact]
    public void UpdateFrom_WhenSourceObjectIsUpdatedInPlaceAndAlsoInACollection_ShouldGiveTheCollectionItsOwnCopy()
    {
        // Arrange
        Address existing = new Address { City = "old", Street = "keep" };
        Contact contact = new Contact { Primary = existing, Addresses = new List<Address> { existing } };
        Address incoming = new Address { City = "new" };
        Contact patch = new Contact { Primary = incoming, Addresses = new List<Address> { incoming } };

        // Act
        contact.UpdateFrom(patch);

        // Assert
        contact.Primary.Should().BeSameAs(existing);
        existing.City.Should().Be("new");
        existing.Street.Should().Be("keep");
        contact.Addresses.Should().ContainSingle().Which.Should().NotBeSameAs(existing).And.NotBeSameAs(incoming);
        contact.Addresses[0].City.Should().Be("new");
    }

    [Fact]
    public void MapTo_WhenCollectionClassKeepsStateInAReadonlyField_ShouldKeepTheReference()
    {
        // Arrange
        ReadOnlyNameTeam team = new ReadOnlyNameTeam("core") { "a" };
        ReadOnlyNameTeamHolder holder = new ReadOnlyNameTeamHolder { Team = team };

        // Act
        ReadOnlyNameTeamHolder copy = holder.MapTo<ReadOnlyNameTeamHolder>();

        // Assert
        copy.Team.Should().BeSameAs(team);
        copy.Team!.Name.Should().Be("core");
    }

    [Fact]
    public void MapTo_WhenCollectionClassKeepsStateInAPrivateField_ShouldKeepTheReference()
    {
        // Arrange
        OwnedTeam team = new OwnedTeam { "a" };
        team.AssignOwner("ahmad");
        OwnedTeamHolder holder = new OwnedTeamHolder { Team = team };

        // Act
        OwnedTeamHolder copy = holder.MapTo<OwnedTeamHolder>();

        // Assert
        copy.Team.Should().BeSameAs(team);
        copy.Team!.Owner.Should().Be("ahmad");
    }

    [Fact]
    public void MapTo_WhenCollectionClassHasNoStateOfItsOwn_ShouldCreateANewCollection()
    {
        // Arrange
        PlainTeam team = new PlainTeam { "a", "b" };
        PlainTeamHolder holder = new PlainTeamHolder { Team = team };

        // Act
        PlainTeamHolder copy = holder.MapTo<PlainTeamHolder>();

        // Assert
        copy.Team.Should().NotBeSameAs(team);
        copy.Team.Should().Equal("a", "b");
    }

    [Fact]
    public void UpdateFrom_WhenOnePatchObjectFillsTwoProperties_ShouldNotAliasThem()
    {
        // Arrange
        Address home = new Address { City = "H", Street = "HS" };
        TwoAddresses target = new TwoAddresses { Home = home };
        AddressPatch shared = new AddressPatch { City = "X" };
        TwoAddressesPatch patch = new TwoAddressesPatch { Home = shared, Work = shared };

        // Act
        target.UpdateFrom(patch);

        // Assert
        target.Home.Should().BeSameAs(home);
        home.City.Should().Be("X");
        home.Street.Should().Be("HS");
        target.Work.Should().NotBeSameAs(home);
        target.Work!.City.Should().Be("X");
        target.Work.Street.Should().BeNull();
    }

    [Fact]
    public void UpdateFrom_WhenAnonymousPatchTargetsAnObjectTypedProperty_ShouldMergeIntoTheExistingObject()
    {
        // Arrange
        Address address = new Address { City = "A", Street = "S" };
        PayloadHolder holder = new PayloadHolder { Payload = address };
        object patch = new { Payload = new { City = "B" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Payload.Should().BeSameAs(address);
        address.City.Should().Be("B");
        address.Street.Should().Be("S");
    }

    [Fact]
    public void UpdateFrom_WhenAnonymousPatchTargetsABaseTypedProperty_ShouldMergeIntoTheDerivedObject()
    {
        // Arrange
        Dog dog = new Dog { Name = "rex", Breed = "lab" };
        AnimalHolder holder = new AnimalHolder { Pet = dog };
        object patch = new { Pet = new { Name = "max" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Pet.Should().BeSameAs(dog);
        dog.Name.Should().Be("max");
        dog.Breed.Should().Be("lab");
    }

    [Fact]
    public void UpdateFrom_WhenAnonymousPatchTargetsANullBaseTypedProperty_ShouldCreateThePropertyType()
    {
        // Arrange
        AnimalHolder holder = new AnimalHolder();
        object patch = new { Pet = new { Name = "max" } };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Pet.Should().BeOfType<Animal>().Which.Name.Should().Be("max");
    }

    [Fact]
    public void UpdateFrom_WhenAnonymousPatchTargetsANullObjectTypedProperty_ShouldAssignTheAnonymousObject()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder();
        object value = new { City = "B" };
        object patch = new { Payload = value };

        // Act
        holder.UpdateFrom(patch);

        // Assert
        holder.Payload.Should().BeSameAs(value);
    }

    [Fact]
    public void MapTo_WhenOneListIsReferencedTwice_ShouldMapItToOneCopy()
    {
        // Arrange
        List<Address> addresses = new List<Address> { new Address { City = "A" } };
        TwoAddressLists source = new TwoAddressLists { First = addresses, Second = addresses };

        // Act
        TwoAddressLists copy = source.MapTo<TwoAddressLists>();

        // Assert
        copy.First.Should().NotBeSameAs(addresses);
        copy.Second.Should().BeSameAs(copy.First);
        copy.First!.Should().ContainSingle().Which.City.Should().Be("A");
    }

    [Fact]
    public void MapTo_WhenListContainsItself_ShouldReuseTheCopy()
    {
        // Arrange
        List<object> list = new List<object> { "item" };
        list.Add(list);
        PayloadHolder holder = new PayloadHolder { Payload = list };

        // Act
        PayloadHolder copy = holder.MapTo<PayloadHolder>();

        // Assert
        List<object> copiedList = copy.Payload.Should().BeOfType<List<object>>().Subject;
        copiedList.Should().NotBeSameAs(list);
        copiedList[0].Should().Be("item");
        copiedList[1].Should().BeSameAs(copiedList);
    }

    [Fact]
    public void MapTo_WhenArrayContainsItself_ShouldReuseTheCopy()
    {
        // Arrange
        object[] array = new object[2];
        array[0] = "item";
        array[1] = array;
        PayloadHolder holder = new PayloadHolder { Payload = array };

        // Act
        PayloadHolder copy = holder.MapTo<PayloadHolder>();

        // Assert
        object[] copiedArray = copy.Payload.Should().BeOfType<object[]>().Subject;
        copiedArray.Should().NotBeSameAs(array);
        copiedArray[1].Should().BeSameAs(copiedArray);
    }

    [Fact]
    public void MapTo_WhenListsNestDeeperThanSixteenLevels_ShouldThrowInvalidOperationException()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = CreateNestedLists(20) };

        // Act
        Action act = () => holder.MapTo<PayloadHolder>();

        // Assert
        act.Should().Throw<InvalidOperationException>().WithMessage("*16 levels*");
    }

    [Fact]
    public void MapTo_WhenListsNestFewLevels_ShouldMapEveryLevel()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = CreateNestedLists(10) };

        // Act
        PayloadHolder copy = holder.MapTo<PayloadHolder>();

        // Assert
        copy.Payload.Should().BeOfType<List<object>>().And.NotBeSameAs(holder.Payload);
    }

    [Fact]
    public void MapTo_WhenFlatListHasManyObjects_ShouldNotCountItemsAsLevels()
    {
        // Arrange
        Order order = new Order
        {
            Lines = Enumerable.Range(1, 40).Select(index => new OrderLine { Product = $"p{index}" }).ToList(),
        };

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Lines.Should().HaveCount(40);
    }

    [Fact]
    public void MapTo_WhenCollectionClassHasItsOwnProperties_ShouldKeepTheReference()
    {
        // Arrange
        Team team = new Team { "a", "b" };
        team.Name = "core";
        TeamHolder holder = new TeamHolder { Team = team };

        // Act
        TeamHolder copy = holder.MapTo<TeamHolder>();

        // Assert
        copy.Team.Should().BeSameAs(team);
        copy.Team!.Name.Should().Be("core");
        copy.Team.Should().Equal("a", "b");
    }

    [Fact]
    public void MapTo_WhenDtoMapsToAnEnumerableDomainProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        BasketHolderDto source = new BasketHolderDto { Basket = new BasketDto { CustomerId = 7 } };

        // Act
        Action act = () => source.MapTo<BasketHolder>();

        // Assert
        act.Should().Throw<InvalidCastException>().WithMessage("*'Basket'*");
    }

    [Fact]
    public void MapTo_WhenSameTypeStructHoldsAList_ShouldShareTheList()
    {
        // Arrange
        ListStructHolder holder = new ListStructHolder { Value = new ListStruct { Items = new List<int> { 1 } } };

        // Act
        ListStructHolder copy = holder.MapTo<ListStructHolder>();

        // Assert
        copy.Value.Items.Should().BeSameAs(holder.Value.Items);
    }

    [Fact]
    public void UpdateFrom_WhenOwnTypeIsInAMicrosoftNamespace_ShouldMergeThePatchIntoTheExistingObject()
    {
        // Arrange
        (Type buyerType, Type addressType) = EmitOwnTypesInMicrosoftNamespace();
        object address = CreateOwnAddress(addressType, "A", "S");
        object buyer = Activator.CreateInstance(buyerType)!;
        buyerType.GetProperty("Address")!.SetValue(buyer, address);

        // Act
        buyer.UpdateFrom(new { Address = new { City = "B" } });

        // Assert
        buyerType.GetProperty("Address")!.GetValue(buyer).Should().BeSameAs(address);
        addressType.GetProperty("City")!.GetValue(address).Should().Be("B");
        addressType.GetProperty("Street")!.GetValue(address).Should().Be("S");
    }

    [Fact]
    public void UpdateFrom_WhenOwnTypeIsInAMicrosoftNamespaceAndGetsACompleteValue_ShouldUpdateItInPlace()
    {
        // Arrange
        (Type buyerType, Type addressType) = EmitOwnTypesInMicrosoftNamespace();
        object address = CreateOwnAddress(addressType, "A", "S");
        object buyer = Activator.CreateInstance(buyerType)!;
        buyerType.GetProperty("Address")!.SetValue(buyer, address);
        object source = Activator.CreateInstance(buyerType)!;
        buyerType.GetProperty("Address")!.SetValue(source, CreateOwnAddress(addressType, "B", null));

        // Act
        buyer.UpdateFrom(source);

        // Assert
        buyerType.GetProperty("Address")!.GetValue(buyer).Should().BeSameAs(address);
        addressType.GetProperty("City")!.GetValue(address).Should().Be("B");
        addressType.GetProperty("Street")!.GetValue(address).Should().Be("S");
    }

    [Fact]
    public void MapTo_WhenCollectionClassImplementsICollectionItself_ShouldRebuildIt()
    {
        // Arrange
        AddressList addresses = new AddressList { new Address { City = "A" } };
        AddressListHolder holder = new AddressListHolder { Addresses = addresses };

        // Act
        AddressListHolder copy = holder.MapTo<AddressListHolder>();
        copy.Addresses!.Add(new Address { City = "X" });

        // Assert
        copy.Addresses.Should().NotBeSameAs(addresses);
        addresses.Should().ContainSingle();
        copy.Addresses.First().Should().NotBeSameAs(addresses.First());
        copy.Addresses.First().City.Should().Be("A");
    }

    [Fact]
    public void UpdateFrom_WhenCollectionClassImplementsICollectionItself_ShouldNotHoldTheSourceCollection()
    {
        // Arrange
        AddressListHolder entity = new AddressListHolder { Addresses = new AddressList() };
        AddressList incoming = new AddressList { new Address { City = "A" } };

        // Act
        entity.UpdateFrom(new AddressListHolder { Addresses = incoming });

        // Assert
        entity.Addresses.Should().NotBeSameAs(incoming);
        entity.Addresses!.Should().ContainSingle().Which.City.Should().Be("A");
    }

    [Fact]
    public void UpdateFrom_WhenTargetHoldsOneAddressTwice_ShouldNotChangeTheSourceGraph()
    {
        // Arrange
        GeoAddress shared = new GeoAddress { City = "home" };
        GeoOrder order = new GeoOrder { Billing = shared, Shipping = shared };
        Geo billingGeo = new Geo(1) { Label = "billing-geo" };
        Geo shippingGeo = new Geo(2) { Label = "shipping-geo" };
        GeoOrder source = new GeoOrder
        {
            Billing = new GeoAddress { City = "b", Geo = billingGeo },
            Shipping = new GeoAddress { City = "s", Geo = shippingGeo },
        };

        // Act
        order.UpdateFrom(source);

        // Assert
        billingGeo.Label.Should().Be("billing-geo");
        shippingGeo.Label.Should().Be("shipping-geo");
        source.Billing.City.Should().Be("b");
        source.Billing.Geo.Should().BeSameAs(billingGeo);
        order.Billing.Should().BeSameAs(shared);
        shared.City.Should().Be("s");
        shared.Geo.Should().BeSameAs(shippingGeo);
    }

    [Fact]
    public void UpdateFrom_WhenTargetHoldsOneAddressTwiceAndAStructSharesASourceObject_ShouldNotChangeIt()
    {
        // Arrange
        GeoAddress shared = new GeoAddress { City = "home" };
        GeoOrder order = new GeoOrder { Billing = shared, Shipping = shared };
        GeoAddress billingRef = new GeoAddress { City = "billing-ref" };
        GeoAddress shippingRef = new GeoAddress { City = "shipping-ref" };
        GeoOrder source = new GeoOrder
        {
            Billing = new GeoAddress { Inner = new GeoAddress { Pin = new GeoPin { Ref = billingRef } } },
            Shipping = new GeoAddress { Inner = new GeoAddress { Pin = new GeoPin { Ref = shippingRef } } },
        };

        // Act
        order.UpdateFrom(source);

        // Assert
        billingRef.City.Should().Be("billing-ref");
        shippingRef.City.Should().Be("shipping-ref");
        shared.Inner!.Pin.Ref.Should().BeSameAs(shippingRef);
    }

    [Fact]
    public void UpdateFrom_WhenTargetHoldsOneHolderTwiceAndGetsBoxedStructs_ShouldNotChangeTheSourceBox()
    {
        // Arrange
        PayloadHolder shared = new PayloadHolder();
        TwoPayloads target = new TwoPayloads { First = shared, Second = shared };
        GeoAddress firstRef = new GeoAddress { City = "first" };
        GeoAddress secondRef = new GeoAddress { City = "second" };
        TwoPayloads source = new TwoPayloads
        {
            First = new PayloadHolder { Payload = new GeoPin { Ref = firstRef } },
            Second = new PayloadHolder { Payload = new GeoPin { Ref = secondRef } },
        };

        // Act
        target.UpdateFrom(source);

        // Assert
        source.First.Payload.Should().BeOfType<GeoPin>().Which.Ref.Should().BeSameAs(firstRef);
        shared.Payload.Should().BeOfType<GeoPin>().Which.Ref.Should().BeSameAs(secondRef);
    }

    [Fact]
    public void UpdateFrom_WhenABackReferenceAssignsTheTarget_ShouldNotMergeALaterValueIntoIt()
    {
        // Arrange
        LinkedNode existing = new LinkedNode { Name = "e" };
        LinkedNode target = new LinkedNode { Name = "t", First = existing, Second = existing };
        LinkedNode source = new LinkedNode { Name = "s" };
        LinkedNode last = new LinkedNode { Name = "n3" };
        source.First = new LinkedNode { Name = "n1", Next = source };
        source.Second = new LinkedNode { Name = "n2", Next = last };

        // Act
        target.UpdateFrom(source);

        // Assert
        target.Name.Should().Be("s");
        existing.Name.Should().Be("n2");
        existing.Next.Should().NotBeSameAs(target).And.NotBeSameAs(last);
        existing.Next!.Name.Should().Be("n3");
        source.Name.Should().Be("s");
        source.First!.Next.Should().BeSameAs(source);
    }

    [Fact]
    public void UpdateFrom_WhenObjectTypedPropertyHoldsAnAnonymousObject_ShouldReplaceItWithTheNextAnonymousObject()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder();
        holder.UpdateFrom(new { Payload = new { A = 1 } });
        object next = new { A = 2 };

        // Act
        holder.UpdateFrom(new { Payload = next });

        // Assert
        holder.Payload.Should().BeSameAs(next);
    }

    [Fact]
    public void UpdateFrom_WhenObjectTypedPropertyHoldsAnAnonymousObjectOfAnotherShape_ShouldReplaceIt()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder();
        holder.UpdateFrom(new { Payload = new { A = 1 } });
        object next = new { B = "x" };

        // Act
        holder.UpdateFrom(new { Payload = next });

        // Assert
        holder.Payload.Should().BeSameAs(next);
    }

    [Fact]
    public void UpdateFrom_WhenOwnSetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        GuardedAge target = new GuardedAge();

        // Act
        Action act = () => target.UpdateFrom(new { Age = -1 });

        // Assert
        act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("value");
    }

    [Fact]
    public void MapTo_WhenOwnSetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        object source = new { Age = -1 };

        // Act
        Action act = () => source.MapTo<GuardedAge>();

        // Assert
        act.Should().ThrowExactly<ArgumentOutOfRangeException>().WithParameterName("value");
    }

    [Fact]
    public void MapTo_WhenOwnGetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        ThrowingGetter source = new ThrowingGetter();

        // Act
        Action act = () => source.MapTo<GuardedAge>();

        // Assert
        act.Should().ThrowExactly<InvalidOperationException>().WithMessage("Age is not loaded.");
    }

    private static (Type Buyer, Type Address) EmitOwnTypesInMicrosoftNamespace()
    {
        AssemblyBuilder assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"OwnTypes{Guid.NewGuid():N}"), AssemblyBuilderAccess.Run);
        ModuleBuilder module = assembly.DefineDynamicModule("OwnTypes");
        Type address = EmitClass(
            module, "Microsoft.Contoso.Ordering.Address", ("City", typeof(string)), ("Street", typeof(string)));
        Type buyer = EmitClass(
            module, "Microsoft.Contoso.Ordering.Buyer", ("Name", typeof(string)), ("Address", address));
        return (buyer, address);
    }

    // Emits a public class with auto-properties (a backing field, a public getter and setter for each).
    private static Type EmitClass(ModuleBuilder module, string fullName, params (string Name, Type Type)[] properties)
    {
        TypeBuilder type = module.DefineType(fullName, TypeAttributes.Public | TypeAttributes.Sealed);
        type.DefineDefaultConstructor(MethodAttributes.Public);
        MethodAttributes accessor = MethodAttributes.Public | MethodAttributes.SpecialName | MethodAttributes.HideBySig;
        foreach ((string name, Type propertyType) in properties)
        {
            FieldBuilder field = type.DefineField($"<{name}>k__BackingField", propertyType, FieldAttributes.Private);
            PropertyBuilder property = type.DefineProperty(name, PropertyAttributes.None, propertyType, null);

            MethodBuilder getter = type.DefineMethod($"get_{name}", accessor, propertyType, Type.EmptyTypes);
            ILGenerator getterIl = getter.GetILGenerator();
            getterIl.Emit(OpCodes.Ldarg_0);
            getterIl.Emit(OpCodes.Ldfld, field);
            getterIl.Emit(OpCodes.Ret);
            property.SetGetMethod(getter);

            MethodBuilder setter = type.DefineMethod($"set_{name}", accessor, null, new[] { propertyType });
            ILGenerator setterIl = setter.GetILGenerator();
            setterIl.Emit(OpCodes.Ldarg_0);
            setterIl.Emit(OpCodes.Ldarg_1);
            setterIl.Emit(OpCodes.Stfld, field);
            setterIl.Emit(OpCodes.Ret);
            property.SetSetMethod(setter);
        }

        // '!' is safe: CreateType only returns null for a TypeBuilder of a module's global type.
        return type.CreateType()!;
    }

    private static object CreateOwnAddress(Type addressType, string city, string? street)
    {
        object address = Activator.CreateInstance(addressType)!;
        addressType.GetProperty("City")!.SetValue(address, city);
        addressType.GetProperty("Street")!.SetValue(address, street);
        return address;
    }

    private static List<object> CreateNestedLists(int levels)
    {
        List<object> root = new List<object>();
        List<object> current = root;
        for (int level = 1; level < levels; level++)
        {
            List<object> next = new List<object>();
            current.Add(next);
            current = next;
        }

        return root;
    }

    private static TreeNode CreateTree(int levels)
    {
        TreeNode root = new TreeNode { Name = "level 1" };
        TreeNode current = root;
        for (int level = 2; level <= levels; level++)
        {
            TreeNode child = new TreeNode { Name = $"level {level}" };
            current.Children.Add(child);
            current = child;
        }

        return root;
    }

    private static Node CreateChain(int levels)
    {
        Node root = new Node { Name = "level 1" };
        Node current = root;
        for (int level = 2; level <= levels; level++)
        {
            Node next = new Node { Name = $"level {level}" };
            current.Next = next;
            current = next;
        }

        return root;
    }

    private static int CountLevels(TreeNodeDto node)
    {
        int levels = 1;
        TreeNodeDto current = node;
        while (current.Children is { Count: > 0 } children)
        {
            levels++;
            current = children[0];
        }

        return levels;
    }

    private static Order CreateOrder()
    {
        return new Order
        {
            Id = 7,
            Status = OrderStatus.Paid,
            Customer = new Customer { Id = 3, Name = "Ahmad" },
            Lines = new List<OrderLine>
            {
                new OrderLine { Product = "Pen", Quantity = 2 },
                new OrderLine { Product = "Book", Quantity = 1 },
            },
            Tags = new List<string> { "gift", "urgent" },
        };
    }

    public enum OrderStatus
    {
        Pending,
        Paid,
        Shipped,
    }

    public sealed class Order
    {
        public int Id { get; set; }

        public OrderStatus Status { get; set; }

        public Customer? Customer { get; set; }

        public List<OrderLine> Lines { get; set; } = new List<OrderLine>();

        public List<string> Tags { get; set; } = new List<string>();
    }

    public sealed class Customer
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Email { get; set; }
    }

    public sealed class CustomerPatch
    {
        public string? Name { get; set; }

        public string? Email { get; set; }
    }

    public sealed class OrderLine
    {
        public string Product { get; set; } = string.Empty;

        public int Quantity { get; set; }
    }

    public sealed class OrderDto
    {
        public int Id { get; set; }

        public OrderStatus Status { get; set; }

        public CustomerDto? Customer { get; set; }

        public OrderLineDto[]? Lines { get; set; }

        public string Note { get; set; } = "default note";

        public string Computed => "computed";
    }

    public sealed class OrderListsDto
    {
        public List<OrderLineDto>? Lines { get; set; }

        public IEnumerable<string>? Tags { get; set; }
    }

    public sealed class OrderSummaryDto
    {
        public string? Id { get; set; }

        public string? Status { get; set; }

        public string? Total { get; set; }
    }

    public sealed class OrderWithImmutableCustomerDto
    {
        public ImmutableCustomerDto? Customer { get; set; }
    }

    public sealed class CustomerDto
    {
        public string? Id { get; set; }

        public string? Name { get; set; }
    }

    public sealed class ImmutableCustomerDto
    {
        public ImmutableCustomerDto(string name)
        {
            Name = name;
        }

        public string Name { get; }
    }

    public sealed class OrderLineDto
    {
        public string? Product { get; set; }

        public int Quantity { get; set; }
    }

    public sealed class Node
    {
        public string? Name { get; set; }

        public Node? Next { get; set; }
    }

    public sealed class NodeDto
    {
        public string? Name { get; set; }

        public NodeDto? Next { get; set; }
    }

    public sealed class Account
    {
        public int Id { get; private set; }

        public bool IsAdmin { get; private set; }

        public string? Name { get; set; }
    }

    public sealed class Member
    {
        public string Role { get; init; } = "user";

        public string? Name { get; set; }
    }

    public sealed class Profile
    {
        public string? Name { get; set; }

        public bool IsLocked { get; set; }

        public int Age { get; set; }
    }

    public sealed class ProfilePatch
    {
        public string? Name { get; set; }

        public bool? IsLocked { get; set; }

        public int? Age { get; set; }
    }

    public sealed class Address
    {
        public string? City { get; set; }

        public string? Street { get; set; }
    }

    public sealed class Person
    {
        public string? Name { get; set; }

        public Address? Address { get; set; }

        public List<string> Tags { get; set; } = new List<string>();
    }

    public sealed class Frozen
    {
        public string? Code { get; init; }
    }

    public sealed class FrozenHolder
    {
        public Frozen? Value { get; set; }
    }

    public sealed class HashSetDto
    {
        public HashSet<long>? Values { get; set; }
    }

    public sealed class OrderCollectionsDto
    {
        public ObservableCollection<OrderLineDto>? Lines { get; set; }

        public Collection<string>? Tags { get; set; }
    }

    public sealed class LinkedSetDto
    {
        public LinkedList<string>? Lines { get; set; }

        public ISet<string>? Tags { get; set; }
    }

    public sealed class ReadOnlyCollectionDto
    {
        public ReadOnlyCollection<int>? Values { get; set; }
    }

    public sealed class ScoresDto
    {
        public Dictionary<string, int>? Scores { get; set; }
    }

    public sealed class LongScoresDto
    {
        public Dictionary<string, long>? Scores { get; set; }
    }

    public sealed class TreeNode
    {
        public string? Name { get; set; }

        public List<TreeNode> Children { get; set; } = new List<TreeNode>();
    }

    public sealed class TreeNodeDto
    {
        public string? Name { get; set; }

        public List<TreeNodeDto>? Children { get; set; }
    }

    public struct Point
    {
        public int X { get; set; }

        public int Y { get; set; }
    }

    public sealed class PointClass
    {
        public int X { get; set; }

        public int Y { get; set; }
    }

    public sealed class PointSource
    {
        public PointClass? P { get; set; }
    }

    public sealed class PointStructDto
    {
        public Point P { get; set; }
    }

    public sealed class NullablePointDto
    {
        public Point? P { get; set; }
    }

    public sealed class IntArrayDto
    {
        public int[]? Values { get; set; }
    }

    public class BaseEntity
    {
        public int Id { get; set; }

        public string? Name { get; set; }
    }

    public sealed class DerivedEntity : BaseEntity
    {
        public new string? Id { get; set; }
    }

    public sealed class CaseCollisionDto
    {
        public string? Name { get; set; }

        public string? NAME { get; set; }
    }

    public sealed class Employee
    {
        public string? Name { get; set; }

        public Employee? Manager { get; set; }

        public List<Employee> Reports { get; set; } = new List<Employee>();
    }

    public sealed class EmployeeDto
    {
        public string? Name { get; set; }

        public Employee? Manager { get; set; }

        public List<Employee> Reports { get; set; } = new List<Employee>();
    }

    public sealed class ShopOrder
    {
        public int Number { get; set; }

        public ShopCustomer? Customer { get; set; }
    }

    public sealed class ShopCustomer
    {
        public string? Name { get; set; }

        public List<ShopOrder> Orders { get; set; } = new List<ShopOrder>();
    }

    public sealed class ShopOrderDto
    {
        public int Number { get; set; }

        public ShopCustomer? Customer { get; set; }
    }

    public sealed class Loop
    {
        public string? Name { get; set; }

        public Loop? Self { get; set; }
    }

    public sealed class LoopHolder
    {
        public Loop? Self { get; set; }
    }

    public sealed class AccountHolder
    {
        public Account? Account { get; set; }
    }

    public sealed class Wallet
    {
        private decimal _balance;

        public string? Owner { get; set; }

        public decimal Balance => _balance;

        public void Deposit(decimal amount)
        {
            _balance += amount;
        }
    }

    public sealed class WalletHolder
    {
        public Wallet? Wallet { get; set; }
    }

    public sealed class JsonHolder
    {
        public JsonObject? Meta { get; set; }
    }

    public sealed class PayloadHolder
    {
        public object? Payload { get; set; }
    }

    public sealed class QueueHolder
    {
        public Queue<int>? Queue { get; set; }
    }

    public sealed class Basket : IEnumerable<int>
    {
        public int CustomerId { get; set; }

        public IEnumerator<int> GetEnumerator()
        {
            return Enumerable.Empty<int>().GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    public sealed class BasketDto
    {
        public int CustomerId { get; set; }
    }

    public sealed class BasketHolder
    {
        public Basket? Basket { get; set; }
    }

    public sealed class BasketHolderDto
    {
        public BasketDto? Basket { get; set; }
    }

    public sealed record InitRecord
    {
        public string? Name { get; init; }

        public int Age { get; init; }
    }

    public sealed class MemberHolder
    {
        public Member? Member { get; set; }
    }

    public class Animal
    {
        public string? Name { get; set; }
    }

    public sealed class Dog : Animal
    {
        public string? Breed { get; set; }
    }

    public sealed class Cat : Animal
    {
        public int Lives { get; set; }
    }

    public sealed class AnimalHolder
    {
        public Animal? Pet { get; set; }
    }

    public sealed class Permission
    {
        public string? Role { get; init; }

        public string? Scope { get; init; }
    }

    public sealed class PermissionHolder
    {
        public Permission? Permission { get; set; }
    }

    public sealed class RecordHolder
    {
        public InitRecord? Record { get; set; }
    }

    public sealed class AddressPatch
    {
        public string? City { get; set; }
    }

    public sealed class TwoAddresses
    {
        public Address? Home { get; set; }

        public Address? Work { get; set; }
    }

    public sealed class TwoAddressesPatch
    {
        public AddressPatch? Home { get; set; }

        public AddressPatch? Work { get; set; }
    }

    public sealed class TwoAddressLists
    {
        public List<Address>? First { get; set; }

        public List<Address>? Second { get; set; }
    }

    public sealed class Team : List<string>
    {
        public string? Name { get; set; }
    }

    public sealed class TeamHolder
    {
        public Team? Team { get; set; }
    }

    public struct ListStruct
    {
        public List<int>? Items { get; set; }
    }

    public sealed class ListStructHolder
    {
        public ListStruct Value { get; set; }
    }

    public sealed record Money(decimal Amount, string Currency);

    public sealed class Product
    {
        public string? Name { get; set; }

        public Money? Price { get; set; }
    }

    public readonly record struct Coordinates(int X, int Y);

    public sealed class CoordinatesHolder
    {
        public Coordinates Position { get; set; }
    }

    public sealed class JsonElementHolder
    {
        public JsonElement Meta { get; set; }
    }

    public sealed class VersionHolder
    {
        public Version? Version { get; set; }
    }

    public sealed class TupleHolder
    {
        public (int Id, string Name) Pair { get; set; }
    }

    public sealed class Grade
    {
        public Grade(int value)
        {
            Value = value;
        }

        public int Value { get; }
    }

    public sealed class GradeHolder
    {
        public Grade? Grade { get; set; }
    }

    public sealed class InitRecordPatch
    {
        public string? Name { get; set; }
    }

    public sealed class RecordPatchHolder
    {
        public InitRecordPatch? Record { get; set; }
    }

    public sealed class CultureHolder
    {
        public CultureInfo? Culture { get; set; }
    }

    public sealed class IpAddressHolder
    {
        public IPAddress? Address { get; set; }
    }

    public sealed class Contact
    {
        public Address? Primary { get; set; }

        public List<Address> Addresses { get; set; } = new List<Address>();
    }

    public sealed class ReadOnlyNameTeam : List<string>
    {
        private readonly string? _name;

        public ReadOnlyNameTeam()
        {
        }

        public ReadOnlyNameTeam(string name)
        {
            _name = name;
        }

        public string? Name => _name;
    }

    public sealed class ReadOnlyNameTeamHolder
    {
        public ReadOnlyNameTeam? Team { get; set; }
    }

    public sealed class OwnedTeam : List<string>
    {
        private string? _owner;

        public string? Owner => _owner;

        public void AssignOwner(string owner)
        {
            _owner = owner;
        }
    }

    public sealed class OwnedTeamHolder
    {
        public OwnedTeam? Team { get; set; }
    }

    public sealed class PlainTeam : List<string>
    {
    }

    public sealed class PlainTeamHolder
    {
        public PlainTeam? Team { get; set; }
    }

    public sealed class AddressList : ICollection<Address>
    {
        private readonly List<Address> _items = new List<Address>();

        public int Count => _items.Count;

        public bool IsReadOnly => false;

        public void Add(Address item)
        {
            _items.Add(item);
        }

        public void Clear()
        {
            _items.Clear();
        }

        public bool Contains(Address item)
        {
            return _items.Contains(item);
        }

        public void CopyTo(Address[] array, int arrayIndex)
        {
            _items.CopyTo(array, arrayIndex);
        }

        public bool Remove(Address item)
        {
            return _items.Remove(item);
        }

        public IEnumerator<Address> GetEnumerator()
        {
            return _items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    public sealed class AddressListHolder
    {
        public AddressList? Addresses { get; set; }
    }

    public sealed class Geo
    {
        private readonly int _id;

        public Geo()
        {
        }

        public Geo(int id)
        {
            _id = id;
        }

        public int Id => _id;

        public string? Label { get; set; }
    }

    public struct GeoPin
    {
        public GeoAddress? Ref { get; set; }
    }

    public sealed class GeoAddress
    {
        public string? City { get; set; }

        public Geo? Geo { get; set; }

        public GeoAddress? Inner { get; set; }

        public GeoPin Pin { get; set; }
    }

    public sealed class GeoOrder
    {
        public GeoAddress Billing { get; set; } = new GeoAddress();

        public GeoAddress Shipping { get; set; } = new GeoAddress();
    }

    public sealed class TwoPayloads
    {
        public PayloadHolder First { get; set; } = new PayloadHolder();

        public PayloadHolder Second { get; set; } = new PayloadHolder();
    }

    public sealed class LinkedNode
    {
        public string? Name { get; set; }

        public LinkedNode? First { get; set; }

        public LinkedNode? Second { get; set; }

        public LinkedNode? Next { get; set; }
    }

    public sealed class GuardedAge
    {
        private int _age;

        public int Age
        {
            get => _age;
            set => _age = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
        }
    }

    public sealed class ThrowingGetter
    {
        public int Age => throw new InvalidOperationException("Age is not loaded.");
    }
}
