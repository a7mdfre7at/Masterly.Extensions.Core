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
using Shouldly;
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
        dto.Id.ShouldBe(7);
        dto.Customer.ShouldNotBeNull();
        dto.Customer!.Name.ShouldBe("Ahmad");
    }

    [Fact]
    public void MapTo_WhenNamesDifferOnlyInCase_ShouldStillCopyThem()
    {
        // Arrange
        object source = new { id = 5, NAME = "Ahmad" };

        // Act
        CustomerDto dto = source.MapTo<CustomerDto>();

        // Assert
        dto.Id.ShouldBe("5");
        dto.Name.ShouldBe("Ahmad");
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
        dto.Id.ShouldBe("12");
        dto.Total.ShouldBe("1.5");
    }

    [Fact]
    public void MapTo_WhenSourceIsAString_ShouldConvertItToANumberAndAnEnum()
    {
        // Arrange
        object source = new { Id = "42", Status = "shipped" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.ShouldBe(42);
        dto.Status.ShouldBe(OrderStatus.Shipped);
    }

    [Fact]
    public void MapTo_WhenSourceIsAnEnum_ShouldConvertItToAString()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderSummaryDto dto = order.MapTo<OrderSummaryDto>();

        // Assert
        dto.Status.ShouldBe("Paid");
    }

    [Fact]
    public void MapTo_WhenPropertyIsANestedObject_ShouldMapItToTheNestedDto()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Customer.ShouldBeOfType<CustomerDto>();
        dto.Customer!.Id.ShouldBe("3");
        dto.Customer.Name.ShouldBe("Ahmad");
    }

    [Fact]
    public void MapTo_WhenListMapsToAnArray_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderDto dto = order.MapTo<OrderDto>();

        // Assert
        dto.Lines.ShouldNotBeNull();
        dto.Lines!.Select(line => line.Product).ShouldBe(new[] { "Pen", "Book" });
        dto.Lines!.Select(line => line.Quantity).ShouldBe(new[] { 2, 1 });
    }

    [Fact]
    public void MapTo_WhenListMapsToAListOrEnumerable_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderListsDto dto = order.MapTo<OrderListsDto>();

        // Assert
        dto.Lines.ShouldBeOfType<List<OrderLineDto>>();
        dto.Lines!.Select(line => line.Product).ShouldBe(new[] { "Pen", "Book" });
        dto.Tags.ShouldNotBeNull();
        dto.Tags!.ShouldBe(new[] { "gift", "urgent" });
    }

    [Fact]
    public void MapTo_WhenTargetHasPropertiesWithoutMatch_ShouldLeaveThemAsInitialized()
    {
        // Arrange
        object source = new { Id = 1, Unrelated = "ignored" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.ShouldBe(1);
        dto.Note.ShouldBe("default note");
    }

    [Fact]
    public void MapTo_WhenTargetPropertyIsReadOnly_ShouldIgnoreIt()
    {
        // Arrange
        object source = new { Id = 9, Computed = "from source" };

        // Act
        OrderDto dto = source.MapTo<OrderDto>();

        // Assert
        dto.Id.ShouldBe(9);
        dto.Computed.ShouldBe("computed");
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
        dto.Customer.ShouldBeNull();
    }

    [Fact]
    public void MapTo_WhenValueCannotBeConverted_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = "not a number" };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Id'*");
    }

    [Fact]
    public void MapTo_WhenEnumNameIsUnknown_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Status = "Lost" };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Status'*");
    }

    [Fact]
    public void MapTo_WhenNestedTypeHasNoParameterlessConstructor_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        Action act = () => order.MapTo<OrderWithImmutableCustomerDto>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*'Customer'*parameterless constructor*");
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
        dto.Name.ShouldBe("loop");
        dto.Next.ShouldBeSameAs(dto);
    }

    [Fact]
    public void MapTo_WhenAcyclicChainIsDeeperThanSixteenLevels_ShouldThrowInvalidOperationException()
    {
        // Arrange
        Node node = CreateChain(20);

        // Act
        Action act = () => node.MapTo<NodeDto>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*deeper than 16*");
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
        dto.Manager.ShouldNotBeSameAs(boss);
        dto.Manager!.Name.ShouldBe("boss");
        dto.Manager.Reports.ShouldHaveSingleItem();
        dto.Manager.Reports[0].Name.ShouldBe("employee");
        dto.Manager.Reports[0].Manager.ShouldBeSameAs(dto.Manager);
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
        copy.ShouldNotBeSameAs(employee);
        copy.Manager.ShouldNotBeSameAs(boss);
        copy.Manager!.Reports.ShouldHaveSingleItem().ShouldBeSameAs(copy);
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
        dto.Customer.ShouldNotBeSameAs(customer);
        dto.Customer!.Name.ShouldBe("Ahmad");
        dto.Customer.Orders.ShouldHaveSingleItem().Customer.ShouldBeSameAs(dto.Customer);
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
        holder.Self.ShouldNotBeSameAs(loop);
        holder.Self!.Name.ShouldBe("loop");
        holder.Self.Self.ShouldBeSameAs(holder.Self);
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
        target.Name.ShouldBe("source");
        target.Self.ShouldBeSameAs(target);
    }

    [Fact]
    public void MapTo_WhenChainIsShallow_ShouldMapEveryLevel()
    {
        // Arrange
        Node node = new Node { Name = "first", Next = new Node { Name = "second" } };

        // Act
        NodeDto dto = node.MapTo<NodeDto>();

        // Assert
        dto.Name.ShouldBe("first");
        dto.Next!.Name.ShouldBe("second");
        dto.Next.Next.ShouldBeNull();
    }

    [Fact]
    public void MapTo_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Order order = null!;

        // Act
        Action act = () => order.MapTo<OrderDto>();

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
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
        customer.Name.ShouldBe("Ahmad");
        customer.Email.ShouldBe("new@example.com");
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
        customer.Name.ShouldBeNull();
        customer.Email.ShouldBe("new@example.com");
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
        result.ShouldBeSameAs(customer);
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
        customer.Id.ShouldBe(8);
        customer.Name.ShouldBe("123");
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
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Id'*");
    }

    [Fact]
    public void UpdateFrom_WhenTargetIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer customer = null!;

        // Act
        Action act = () => customer.UpdateFrom(new CustomerPatch());

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("target");
    }

    [Fact]
    public void UpdateFrom_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        Customer customer = new Customer();

        // Act
        Action act = () => customer.UpdateFrom(null!);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void MapTo_WhenTargetSetterIsPrivate_ShouldNotWriteIt()
    {
        // Arrange
        object source = new { Id = 999, IsAdmin = true, Name = "Ahmad" };

        // Act
        Account account = source.MapTo<Account>();

        // Assert
        account.Id.ShouldBe(0);
        account.IsAdmin.ShouldBeFalse();
        account.Name.ShouldBe("Ahmad");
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
        account.Id.ShouldBe(0);
        account.IsAdmin.ShouldBeFalse();
        account.Name.ShouldBe("Omar");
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
        member.Role.ShouldBe("user");
        member.Name.ShouldBe("Ahmad");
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
        profile.Name.ShouldBe("Alice2");
        profile.IsLocked.ShouldBeTrue();
        profile.Age.ShouldBe(30);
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
        profile.IsLocked.ShouldBeFalse();
        profile.Age.ShouldBe(30);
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
        person.Address.ShouldBeSameAs(address);
        person.Address!.City.ShouldBe("Irbid");
        person.Address.Street.ShouldBe("Main");
        person.Name.ShouldBe("Ahmad");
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
        person.Address.ShouldNotBeNull();
        person.Address!.City.ShouldBe("Irbid");
        person.Address.Street.ShouldBeNull();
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
        person.Address.ShouldNotBeSameAs(address);
        person.Address!.City.ShouldBe("Irbid");
        person.Address.Street.ShouldBeNull();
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
        dto.P.X.ShouldBe(5);
        dto.P.Y.ShouldBe(2);
    }

    [Fact]
    public void MapTo_WhenListTypeMatches_ShouldCreateANewList()
    {
        // Arrange
        Person person = new Person { Tags = new List<string> { "t1" } };

        // Act
        Person copy = person.MapTo<Person>();

        // Assert
        copy.Tags.ShouldNotBeSameAs(person.Tags);
        copy.Tags.ShouldBe(new[] { "t1" });
    }

    [Fact]
    public void MapTo_WhenNestedObjectTypeMatches_ShouldCreateANewInstance()
    {
        // Arrange
        Person person = new Person { Address = new Address { City = "Amman", Street = "Main" } };

        // Act
        Person copy = person.MapTo<Person>();

        // Assert
        copy.Address.ShouldNotBeSameAs(person.Address);
        copy.Address!.City.ShouldBe("Amman");
        copy.Address.Street.ShouldBe("Main");
    }

    [Fact]
    public void MapTo_WhenNestedObjectHasInitProperties_ShouldCopyItIntoANewInstance()
    {
        // Arrange
        FrozenHolder holder = new FrozenHolder { Value = new Frozen { Code = "A1" } };

        // Act
        FrozenHolder copy = holder.MapTo<FrozenHolder>();

        // Assert
        copy.Value.ShouldNotBeSameAs(holder.Value);
        copy.Value!.Code.ShouldBe("A1");
    }

    [Fact]
    public void MapTo_WhenNestedObjectHasPrivateSetters_ShouldKeepTheReference()
    {
        // Arrange
        AccountHolder holder = new AccountHolder { Account = new Account { Name = "Ahmad" } };

        // Act
        AccountHolder copy = holder.MapTo<AccountHolder>();

        // Assert
        copy.Account.ShouldBeSameAs(holder.Account);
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
        copy.Wallet.ShouldBeSameAs(wallet);
        copy.Wallet!.Balance.ShouldBe(100m);
    }

    [Fact]
    public void MapTo_WhenPropertyIsAJsonObject_ShouldAssignTheReference()
    {
        // Arrange
        JsonHolder holder = new JsonHolder { Meta = new JsonObject { ["a"] = 1 } };

        // Act
        JsonHolder copy = holder.MapTo<JsonHolder>();

        // Assert
        copy.Meta.ShouldBeSameAs(holder.Meta);
        copy.Meta!.ToJsonString().ShouldBe("{\"a\":1}");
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
        copy.Payload.ShouldBeSameAs(payload);
    }

    [Fact]
    public void MapTo_WhenPropertyIsAQueue_ShouldAssignTheReference()
    {
        // Arrange
        QueueHolder holder = new QueueHolder { Queue = new Queue<int>(new[] { 1, 2 }) };

        // Act
        QueueHolder copy = holder.MapTo<QueueHolder>();

        // Assert
        copy.Queue.ShouldBeSameAs(holder.Queue);
    }

    [Fact]
    public void MapTo_WhenSourceIsEnumerableButDestinationIsNot_ShouldMapItsProperties()
    {
        // Arrange
        Basket basket = new Basket { CustomerId = 7 };

        // Act
        BasketDto dto = basket.MapTo<BasketDto>();

        // Assert
        dto.CustomerId.ShouldBe(7);
    }

    [Fact]
    public void MapTo_WhenNestedEnumerableMapsToAnObjectProperty_ShouldMapItsProperties()
    {
        // Arrange
        BasketHolder holder = new BasketHolder { Basket = new Basket { CustomerId = 7 } };

        // Act
        BasketHolderDto dto = holder.MapTo<BasketHolderDto>();

        // Assert
        dto.Basket!.CustomerId.ShouldBe(7);
    }

    [Fact]
    public void MapTo_WhenTargetIsARecordWithInitProperties_ShouldFillThem()
    {
        // Arrange
        object source = new { Name = "Ahmad", Age = 3 };

        // Act
        InitRecord record = source.MapTo<InitRecord>();

        // Assert
        record.Name.ShouldBe("Ahmad");
        record.Age.ShouldBe(3);
    }

    [Fact]
    public void MapTo_WhenTargetPropertyIsInitOnly_ShouldWriteIt()
    {
        // Arrange
        object source = new { Role = "admin", Name = "Ahmad" };

        // Act
        Member member = source.MapTo<Member>();

        // Assert
        member.Role.ShouldBe("admin");
        member.Name.ShouldBe("Ahmad");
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
        holder.Member.ShouldBeSameAs(member);
        member.Role.ShouldBe("user");
        member.Name.ShouldBe("Ahmad");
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
        holder.Member!.Role.ShouldBe("admin");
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
        holder.Pet.ShouldBeOfType<Cat>().Lives.ShouldBe(9);
        holder.Pet!.Name.ShouldBe("tom");
        holder.Pet.ShouldNotBeSameAs(patch.Pet);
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
        holder.Pet.ShouldBeSameAs(dog);
        dog.Name.ShouldBe("max");
        dog.Breed.ShouldBe("lab");
    }

    [Fact]
    public void MapTo_WhenTargetIsAHashSetOfAnotherElementType_ShouldMapEveryItem()
    {
        // Arrange
        object source = new { Values = new List<int> { 1, 2, 3 } };

        // Act
        HashSetDto dto = source.MapTo<HashSetDto>();

        // Assert
        dto.Values.ShouldBe(new long[] { 1, 2, 3 }, ignoreOrder: true);
    }

    [Fact]
    public void MapTo_WhenTargetsAreOtherCollectionTypes_ShouldMapEveryItem()
    {
        // Arrange
        Order order = CreateOrder();

        // Act
        OrderCollectionsDto dto = order.MapTo<OrderCollectionsDto>();

        // Assert
        dto.Lines.ShouldBeOfType<ObservableCollection<OrderLineDto>>();
        dto.Lines!.Select(line => line.Product).ShouldBe(new[] { "Pen", "Book" });
        dto.Tags.ShouldBeOfType<Collection<string>>();
        dto.Tags.ShouldBe(new[] { "gift", "urgent" });
    }

    [Fact]
    public void MapTo_WhenTargetsAreALinkedListAndASet_ShouldMapEveryItem()
    {
        // Arrange
        object source = new { Lines = new List<string> { "a", "b" }, Tags = new[] { "x", "y" } };

        // Act
        LinkedSetDto dto = source.MapTo<LinkedSetDto>();

        // Assert
        dto.Lines.ShouldBe(new[] { "a", "b" });
        dto.Tags.ShouldBeOfType<HashSet<string>>();
        dto.Tags.ShouldBe(new[] { "x", "y" }, ignoreOrder: true);
    }

    [Fact]
    public void MapTo_WhenCollectionTargetCannotBeCreated_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Values = new List<int> { 1 } };

        // Act
        Action act = () => source.MapTo<ReadOnlyCollectionDto>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*'Values'*");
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
        dto.Scores.ShouldNotBeSameAs(scores);
        dto.Scores.ShouldBe(scores, ignoreOrder: true);
        dto.Scores!.Comparer.ShouldBeSameAs(StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public void MapTo_WhenDictionaryTypeDiffers_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Scores = new Dictionary<string, int> { ["a"] = 1 } };

        // Act
        Action act = () => source.MapTo<LongScoresDto>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*'Scores'*");
    }

    [Fact]
    public void MapTo_WhenTreeIsDeeperThanEightLevelsWithoutACycle_ShouldMapEveryLevel()
    {
        // Arrange
        TreeNode tree = CreateTree(12);

        // Act
        TreeNodeDto dto = tree.MapTo<TreeNodeDto>();

        // Assert
        CountLevels(dto).ShouldBe(12);
    }

    [Fact]
    public void MapTo_WhenTargetIsAStruct_ShouldCreateAndFillIt()
    {
        // Arrange
        PointSource source = new PointSource { P = new PointClass { X = 3, Y = 4 } };

        // Act
        PointStructDto dto = source.MapTo<PointStructDto>();

        // Assert
        dto.P.X.ShouldBe(3);
        dto.P.Y.ShouldBe(4);
    }

    [Fact]
    public void MapTo_WhenTargetIsANullableStruct_ShouldCreateAndFillIt()
    {
        // Arrange
        PointSource source = new PointSource { P = new PointClass { X = 3, Y = 4 } };

        // Act
        NullablePointDto dto = source.MapTo<NullablePointDto>();

        // Assert
        dto.P.ShouldBe(new Point { X = 3, Y = 4 });
    }

    [Fact]
    public void MapTo_WhenNullItemMapsToAValueTypeElement_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Values = new List<int?> { 1, null } };

        // Act
        Action act = () => source.MapTo<IntArrayDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Values'*");
    }

    [Fact]
    public void MapTo_WhenCollectionMapsToAStringProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Status = new List<string> { "a" } };

        // Act
        Action act = () => source.MapTo<OrderSummaryDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Status'*");
    }

    [Fact]
    public void MapTo_WhenObjectMapsToAStringProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = new Customer { Id = 1 } };

        // Act
        Action act = () => source.MapTo<OrderSummaryDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Id'*");
    }

    [Fact]
    public void MapTo_WhenObjectMapsToACollectionProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Tags = new Customer { Id = 1 } };

        // Act
        Action act = () => source.MapTo<OrderListsDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Tags'*");
    }

    [Fact]
    public void MapTo_WhenNullMapsToANonNullableValueType_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        object source = new { Id = (int?)null };

        // Act
        Action act = () => source.MapTo<OrderDto>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Id'*");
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
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Age'*");
    }

    [Fact]
    public void MapTo_WhenTargetHidesABaseProperty_ShouldWriteTheMostDerivedProperty()
    {
        // Arrange
        object source = new { Id = "x", Name = "Ahmad" };

        // Act
        DerivedEntity entity = source.MapTo<DerivedEntity>();

        // Assert
        entity.Id.ShouldBe("x");
        entity.Name.ShouldBe("Ahmad");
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
        entity.Name.ShouldBe("Ahmad");
    }

    [Fact]
    public void MapTo_WhenSourceHidesABaseProperty_ShouldReadTheMostDerivedProperty()
    {
        // Arrange
        DerivedEntity entity = new DerivedEntity { Id = "abc", Name = "Ahmad" };

        // Act
        CustomerDto dto = entity.MapTo<CustomerDto>();

        // Assert
        dto.Id.ShouldBe("abc");
        dto.Name.ShouldBe("Ahmad");
    }

    [Fact]
    public void MapTo_WhenTargetNamesDifferOnlyInCase_ShouldPreferTheExactCaseMatch()
    {
        // Arrange
        object source = new { NAME = "upper" };

        // Act
        CaseCollisionDto dto = source.MapTo<CaseCollisionDto>();

        // Assert
        dto.NAME.ShouldBe("upper");
        dto.Name.ShouldBeNull();
    }

    [Fact]
    public void MapTo_WhenSourceIsACollection_ShouldThrowArgumentException()
    {
        // Arrange
        List<Order> orders = new List<Order> { CreateOrder(), CreateOrder() };

        // Act
        Action act = () => orders.MapTo<List<OrderDto>>();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("source"),
            thrown => thrown.Message.ShouldMatchWildcard("*Select*"));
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
        holder.Permission.ShouldBeSameAs(permission);
        permission.Role.ShouldBe("user");
        permission.Scope.ShouldBe("read");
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
        holder.Record.ShouldBeSameAs(record);
        record.Name.ShouldBe("a");
        record.Age.ShouldBe(1);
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
        holder.Value.ShouldNotBeSameAs(frozen);
        holder.Value.ShouldNotBeSameAs(patch.Value);
        holder.Value!.Code.ShouldBe("B2");
        frozen.Code.ShouldBe("A1");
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
        product.Name.ShouldBe("b");
        product.Price.ShouldBe(new Money(9, "EUR"));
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
        holder.Position.ShouldBe(new Coordinates(1, 2));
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
        holder.Meta.GetProperty("v").GetInt32().ShouldBe(2);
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
        holder.Meta.GetProperty("v").GetInt32().ShouldBe(2);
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
        holder.Version.ShouldBe(new Version(2, 5));
        existing.ShouldBe(new Version(1, 0));
    }

    [Fact]
    public void UpdateFrom_WhenObjectTypedPropertyHoldsAVersion_ShouldReplaceIt()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = new Version(1, 0) };

        // Act
        holder.UpdateFrom(new PayloadHolder { Payload = new Version(2, 5) });

        // Assert
        holder.Payload.ShouldBe(new Version(2, 5));
    }

    [Fact]
    public void UpdateFrom_WhenValueTuplePropertyWasNeverSet_ShouldSetTheTuple()
    {
        // Arrange
        TupleHolder holder = new TupleHolder();

        // Act
        holder.UpdateFrom(new { Pair = (2, "b") });

        // Assert
        holder.Pair.ShouldBe((2, "b"));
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
        holder.Grade!.Value.ShouldBe(7);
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
        holder.Record.ShouldBeSameAs(record);
        record.Name.ShouldBe("a");
        record.Age.ShouldBe(1);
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
        holder.Culture!.Name.ShouldBe("fr-FR");
        existing.Name.ShouldBe("en-US");
        existing.NumberFormat.NumberDecimalSeparator.ShouldBe(".");
    }

    [Fact]
    public void UpdateFrom_WhenReadOnlyCultureGetsACompleteValue_ShouldReplaceItWithoutThrowing()
    {
        // Arrange
        CultureHolder holder = new CultureHolder { Culture = CultureInfo.InvariantCulture };

        // Act
        holder.UpdateFrom(new { Culture = new CultureInfo("en-US") });

        // Assert
        holder.Culture!.Name.ShouldBe("en-US");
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
        holder.Culture.ShouldBeSameAs(existing);
        existing.NumberFormat.NumberDecimalSeparator.ShouldBe(".");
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
        holder.Address!.ToString().ShouldBe("10.0.0.2");
        existing.ToString().ShouldBe("10.0.0.1");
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
        Should.NotThrow(act);
        holder.Address.ShouldBeSameAs(existing);
        existing.ToString().ShouldBe("10.0.0.1");
    }

    [Fact]
    public void UpdateFrom_WhenFrameworkSetterRejectsTheValue_ShouldThrowInvalidOperationExceptionNamingTheProperty()
    {
        // Arrange
        NumberFormatInfo format = new NumberFormatInfo();

        // Act
        Action act = () => format.UpdateFrom(new { NumberDecimalSeparator = string.Empty });

        // Assert
        Should.Throw<InvalidOperationException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.Message.ShouldMatchWildcard("*'NumberDecimalSeparator'*"),
            thrown => thrown.InnerException.ShouldBeAssignableTo<ArgumentException>());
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
        contact.Primary.ShouldBeSameAs(existing);
        existing.City.ShouldBe("new");
        existing.Street.ShouldBe("keep");
        contact.Addresses.ShouldHaveSingleItem().ShouldNotBeSameAs(existing);
        contact.Addresses.ShouldHaveSingleItem().ShouldNotBeSameAs(incoming);
        contact.Addresses[0].City.ShouldBe("new");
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
        copy.Team.ShouldBeSameAs(team);
        copy.Team!.Name.ShouldBe("core");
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
        copy.Team.ShouldBeSameAs(team);
        copy.Team!.Owner.ShouldBe("ahmad");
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
        copy.Team.ShouldNotBeSameAs(team);
        copy.Team.ShouldBe(new[] { "a", "b" });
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
        target.Home.ShouldBeSameAs(home);
        home.City.ShouldBe("X");
        home.Street.ShouldBe("HS");
        target.Work.ShouldNotBeSameAs(home);
        target.Work!.City.ShouldBe("X");
        target.Work.Street.ShouldBeNull();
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
        holder.Payload.ShouldBeSameAs(address);
        address.City.ShouldBe("B");
        address.Street.ShouldBe("S");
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
        holder.Pet.ShouldBeSameAs(dog);
        dog.Name.ShouldBe("max");
        dog.Breed.ShouldBe("lab");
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
        holder.Pet.ShouldBeOfType<Animal>().Name.ShouldBe("max");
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
        holder.Payload.ShouldBeSameAs(value);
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
        copy.First.ShouldNotBeSameAs(addresses);
        copy.Second.ShouldBeSameAs(copy.First);
        copy.First!.ShouldHaveSingleItem().City.ShouldBe("A");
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
        List<object> copiedList = copy.Payload.ShouldBeOfType<List<object>>();
        copiedList.ShouldNotBeSameAs(list);
        copiedList[0].ShouldBe("item");
        copiedList[1].ShouldBeSameAs(copiedList);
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
        object[] copiedArray = copy.Payload.ShouldBeOfType<object[]>();
        copiedArray.ShouldNotBeSameAs(array);
        copiedArray[1].ShouldBeSameAs(copiedArray);
    }

    [Fact]
    public void MapTo_WhenListsNestDeeperThanSixteenLevels_ShouldThrowInvalidOperationException()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = CreateNestedLists(20) };

        // Act
        Action act = () => holder.MapTo<PayloadHolder>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("*16 levels*");
    }

    [Fact]
    public void MapTo_WhenListsNestFewLevels_ShouldMapEveryLevel()
    {
        // Arrange
        PayloadHolder holder = new PayloadHolder { Payload = CreateNestedLists(10) };

        // Act
        PayloadHolder copy = holder.MapTo<PayloadHolder>();

        // Assert
        copy.Payload.ShouldBeOfType<List<object>>();
        copy.Payload.ShouldNotBeSameAs(holder.Payload);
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
        dto.Lines.ShouldNotBeNull().Count().ShouldBe(40);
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
        copy.Team.ShouldBeSameAs(team);
        copy.Team!.Name.ShouldBe("core");
        copy.Team.ShouldBe(new[] { "a", "b" });
    }

    [Fact]
    public void MapTo_WhenDtoMapsToAnEnumerableDomainProperty_ShouldThrowInvalidCastExceptionNamingTheProperty()
    {
        // Arrange
        BasketHolderDto source = new BasketHolderDto { Basket = new BasketDto { CustomerId = 7 } };

        // Act
        Action act = () => source.MapTo<BasketHolder>();

        // Assert
        Should.Throw<InvalidCastException>(act).Message.ShouldMatchWildcard("*'Basket'*");
    }

    [Fact]
    public void MapTo_WhenSameTypeStructHoldsAList_ShouldShareTheList()
    {
        // Arrange
        ListStructHolder holder = new ListStructHolder { Value = new ListStruct { Items = new List<int> { 1 } } };

        // Act
        ListStructHolder copy = holder.MapTo<ListStructHolder>();

        // Assert
        copy.Value.Items.ShouldBeSameAs(holder.Value.Items);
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
        buyerType.GetProperty("Address")!.GetValue(buyer).ShouldBeSameAs(address);
        addressType.GetProperty("City")!.GetValue(address).ShouldBe("B");
        addressType.GetProperty("Street")!.GetValue(address).ShouldBe("S");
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
        buyerType.GetProperty("Address")!.GetValue(buyer).ShouldBeSameAs(address);
        addressType.GetProperty("City")!.GetValue(address).ShouldBe("B");
        addressType.GetProperty("Street")!.GetValue(address).ShouldBe("S");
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
        copy.Addresses.ShouldNotBeSameAs(addresses);
        addresses.ShouldHaveSingleItem();
        copy.Addresses.First().ShouldNotBeSameAs(addresses.First());
        copy.Addresses.First().City.ShouldBe("A");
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
        entity.Addresses.ShouldNotBeSameAs(incoming);
        entity.Addresses!.ShouldHaveSingleItem().City.ShouldBe("A");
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
        billingGeo.Label.ShouldBe("billing-geo");
        shippingGeo.Label.ShouldBe("shipping-geo");
        source.Billing.City.ShouldBe("b");
        source.Billing.Geo.ShouldBeSameAs(billingGeo);
        order.Billing.ShouldBeSameAs(shared);
        shared.City.ShouldBe("s");
        shared.Geo.ShouldBeSameAs(shippingGeo);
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
        billingRef.City.ShouldBe("billing-ref");
        shippingRef.City.ShouldBe("shipping-ref");
        shared.Inner!.Pin.Ref.ShouldBeSameAs(shippingRef);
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
        source.First.Payload.ShouldBeOfType<GeoPin>().Ref.ShouldBeSameAs(firstRef);
        shared.Payload.ShouldBeOfType<GeoPin>().Ref.ShouldBeSameAs(secondRef);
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
        target.Name.ShouldBe("s");
        existing.Name.ShouldBe("n2");
        existing.Next.ShouldNotBeSameAs(target);
        existing.Next.ShouldNotBeSameAs(last);
        existing.Next!.Name.ShouldBe("n3");
        source.Name.ShouldBe("s");
        source.First!.Next.ShouldBeSameAs(source);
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
        holder.Payload.ShouldBeSameAs(next);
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
        holder.Payload.ShouldBeSameAs(next);
    }

    [Fact]
    public void UpdateFrom_WhenOwnSetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        GuardedAge target = new GuardedAge();

        // Act
        Action act = () => target.UpdateFrom(new { Age = -1 });

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("value");
    }

    [Fact]
    public void MapTo_WhenOwnSetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        object source = new { Age = -1 };

        // Act
        Action act = () => source.MapTo<GuardedAge>();

        // Assert
        Should.Throw<ArgumentOutOfRangeException>(act).ParamName.ShouldBe("value");
    }

    [Fact]
    public void MapTo_WhenOwnGetterThrows_ShouldRethrowTheOriginalException()
    {
        // Arrange
        ThrowingGetter source = new ThrowingGetter();

        // Act
        Action act = () => source.MapTo<GuardedAge>();

        // Assert
        Should.Throw<InvalidOperationException>(act).Message.ShouldMatchWildcard("Age is not loaded.");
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
