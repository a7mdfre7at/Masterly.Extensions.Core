using System;
using System.Collections.Generic;
using System.Linq;
using Shouldly;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Collections;

public sealed class SortByTests
{
    [Theory]
    [InlineData("name")]
    [InlineData("Name ASC")]
    [InlineData("NAME ascending")]
    [InlineData("+name")]
    [InlineData("  name  ")]
    public void SortBy_WhenSortIsAscending_ShouldOrderByTheProperty(string sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(sort);

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Ann", "Bob", "Cid", "Dan" });
    }

    [Theory]
    [InlineData("name desc")]
    [InlineData("-name")]
    [InlineData("Name DESCENDING")]
    [InlineData("-name\tdesc")]
    public void SortBy_WhenSortIsDescending_ShouldOrderByThePropertyDescending(string sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(sort);

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Dan", "Cid", "Bob", "Ann" });
    }

    [Fact]
    public void SortBy_WhenSortHasSeveralClauses_ShouldApplyThemAsThenBy()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy("age, name desc");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Dan", "Ann", "Cid", "Bob" });
    }

    [Fact]
    public void SortBy_WhenSecondaryKeysAreEqual_ShouldKeepTheOriginalOrder()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy("age");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Ann", "Dan", "Bob", "Cid" });
    }

    [Fact]
    public void SortBy_WhenClausesHaveExtraCommas_ShouldIgnoreEmptyClauses()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(",age,, -name,");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Dan", "Ann", "Cid", "Bob" });
    }

    [Theory]
    [InlineData("address.city")]
    [InlineData("Address.City asc")]
    [InlineData("ADDRESS.CITY")]
    public void SortBy_WhenPropertyIsNested_ShouldOrderByTheNestedValue(string sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(sort);

        // Assert
        result.Select(person => person.Address.City).ShouldBe(new[] { "Amman", "Berlin", "Cairo", "Dubai" });
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SortBy_WhenSortIsNullOrWhiteSpace_ShouldKeepTheOriginalOrder(string? sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(sort);

        // Assert
        result.ShouldBeSameAs(people);
    }

    [Fact]
    public void SortBy_WhenPropertyIsUnknown_ShouldNameItWithoutListingTheTypeProperties()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("salary").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*salary*"),
            thrown => thrown.Message.ShouldNotContain("Age", Case.Sensitive),
            thrown => thrown.Message.ShouldNotContain("Address", Case.Sensitive),
            thrown => thrown.Message.ShouldNotContain("Allowed", Case.Sensitive));
    }

    [Fact]
    public void SortBy_WhenNestedPropertyIsUnknown_ShouldNameItWithoutListingTheNestedTypeProperties()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("address.zip").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*address.zip*"),
            thrown => thrown.Message.ShouldNotContain("City", Case.Sensitive));
    }

    [Fact]
    public void SortBy_WhenDirectionIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name sideways").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*sideways*"));
    }

    [Fact]
    public void SortBy_WhenClauseHasThreeWords_ShouldThrowArgumentException()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name desc now").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("sort");
    }

    [Theory]
    [InlineData("ToString")]
    [InlineData("GetHashCode")]
    [InlineData("Item")]
    [InlineData("Secret")]
    [InlineData("WriteOnly")]
    public void SortBy_WhenNameIsAMethodIndexerOrNonPublicMember_ShouldThrowArgumentException(string sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy(sort).ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("sort");
    }

    [Fact]
    public void SortBy_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Person> people = null!;

        // Act
        Action act = () => people.SortBy("name");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void SortByQueryable_WhenSortHasSeveralClauses_ShouldReturnASortedQuery()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy("age desc, name");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Bob", "Cid", "Ann", "Dan" });
    }

    [Fact]
    public void SortByQueryable_WhenSortIsDescendingWithDash_ShouldOrderDescending()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy("-address.city");

        // Assert
        result.Select(person => person.Address.City).ShouldBe(new[] { "Dubai", "Cairo", "Berlin", "Amman" });
    }

    [Fact]
    public void SortByQueryable_WhenSortIsApplied_ShouldBuildAnOrderedExpression()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy("name");

        // Assert
        result.ShouldBeAssignableTo<IOrderedQueryable<Person>>();
        result.Expression.ToString().ShouldContain("OrderBy", Case.Sensitive);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" \t ")]
    public void SortByQueryable_WhenSortIsNullOrWhiteSpace_ShouldReturnTheSameQuery(string? sort)
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy(sort);

        // Assert
        result.ShouldBeSameAs(query);
    }

    [Fact]
    public void SortByQueryable_WhenPropertyIsUnknown_ShouldThrowArgumentException()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        Action act = () => query.SortBy("salary");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*salary*"),
            thrown => thrown.Message.ShouldNotContain("Address", Case.Sensitive));
    }

    [Fact]
    public void SortByQueryable_WhenSourceIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IQueryable<Person> query = null!;

        // Act
        Action act = () => query.SortBy("name");

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("source");
    }

    [Fact]
    public void SortByWithAllowList_WhenPathIsAllowed_ShouldOrderByIt()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy("ADDRESS.CITY desc", "name", "address.city");

        // Assert
        result.Select(person => person.Address.City).ShouldBe(new[] { "Dubai", "Cairo", "Berlin", "Amman" });
    }

    [Fact]
    public void SortByWithAllowList_WhenPathIsNotAllowed_ShouldThrowArgumentExceptionListingTheAllowedNames()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name, age", "name", "address.city").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*'age'*Allowed: name, address.city*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenOnlyTheNavigationIsAllowed_ShouldThrowForTheAllowList()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("address.city", "address").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'address'*not a sortable value*"));
    }

    [Theory]
    [InlineData(null, "address")]
    [InlineData("", "tags")]
    [InlineData("  ", "other")]
    [InlineData("kind", "address")]
    [InlineData("kind", "tags")]
    public void SortByWithAllowList_WhenAllowedNameIsNotSortable_ShouldThrowForTheAllowList(
        string? sort,
        string allowed)
    {
        // Arrange
        IEnumerable<Sample> samples = CreateSamples();

        // Act
        Action act = () => samples.SortBy(sort, "kind", allowed);

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard($"*'{allowed}'*not a sortable value*"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void SortByQueryableWithAllowList_WhenAllowedNameIsANavigation_ShouldThrowForTheAllowList(string? sort)
    {
        // Arrange
        IQueryable<Contact> query = CreateContacts().AsQueryable();

        // Act
        Action act = () => query.SortBy(sort, "name", "location");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'location'*not a sortable value*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowedNameIsNotSortable_ShouldThrowBeforeEnumeration()
    {
        // Arrange
        int pulled = 0;
        IEnumerable<Sample> samples = CreateSamples().Select(sample =>
        {
            pulled++;
            return sample;
        });

        // Act
        Action act = () => samples.SortBy(null, "tags");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("allowedProperties");
        pulled.ShouldBe(0);
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenAllowedNamesAreSortable_ShouldReturnTheSameQuery()
    {
        // Arrange
        IQueryable<Sample> query = CreateSamples().AsQueryable();

        // Act
        IQueryable<Sample> result = query.SortBy(null, "kind", "score", "version", "address.city");

        // Assert
        result.ShouldBeSameAs(query);
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowedNameIsNotAProperty_ShouldThrowArgumentExceptionForTheAllowList()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name", "salary", "name").ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'salary'*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowedNestedNameIsNotAProperty_ShouldThrowArgumentExceptionForTheAllowList()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        Action act = () => query.SortBy("name", "name", "address.zip");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'address.zip'*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowedNameMatchesSeveralProperties_ShouldThrowForTheAllowList()
    {
        // Arrange
        IEnumerable<CaseCollision> items = new List<CaseCollision> { new CaseCollision("x", "y") };

        // Act
        Action act = () => items.SortBy("Name", "name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*more than one*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenSortNamesAnotherPropertyThatDiffersOnlyByCase_ShouldThrowArgumentException()
    {
        // Arrange
        IEnumerable<CaseCollision> items = CreateCaseCollisions();

        // Act
        Action act = () => items.SortBy("NAME", "Name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*'NAME'*Allowed: Name*"));
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenSortNamesAnotherPropertyThatDiffersOnlyByCase_ShouldThrow()
    {
        // Arrange
        IQueryable<CaseCollision> query = CreateCaseCollisions().AsQueryable();

        // Act
        Action act = () => query.SortBy("Name", "NAME");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*'Name'*Allowed: NAME*"));
    }

    [Theory]
    [InlineData("Name", "x", "y")]
    [InlineData("NAME", "y", "x")]
    public void SortByWithAllowList_WhenSortNamesTheAllowedPropertyOfACaseCollision_ShouldSortByThatProperty(
        string sortAndAllowed,
        string firstName,
        string secondName)
    {
        // Arrange
        IEnumerable<CaseCollision> items = CreateCaseCollisions();

        // Act
        IEnumerable<CaseCollision> result = items.SortBy(sortAndAllowed, sortAndAllowed);

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { firstName, secondName });
    }

    [Fact]
    public void SortByWithAllowList_WhenSortUsesADifferentCasingOfTheAllowedProperty_ShouldSortByIt()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy("-AGE, NAME", "age", "name");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Bob", "Cid", "Ann", "Dan" });
    }

    [Fact]
    public void SortByWithAllowList_WhenSortIsNotAPropertyAndAllowListIsValid_ShouldNotDescribeTheLookupFailure()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("salary", "name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*'salary'*Allowed: name*"),
            thrown => thrown.Message.ShouldNotContain("readable public property", Case.Sensitive));
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowListIsEmpty_ShouldRejectEveryProperty()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name", Array.Empty<string>()).ToList();

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("sort");
    }

    [Fact]
    public void SortByWithAllowList_WhenSortIsNull_ShouldKeepTheOriginalOrder()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        IEnumerable<Person> result = people.SortBy(null, "name");

        // Assert
        result.ShouldBeSameAs(people);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void SortByWithAllowList_WhenSortIsBlankAndAllowedNameIsNotAProperty_ShouldThrowForTheAllowList(
        string? sort)
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy(sort, "name", "bogus");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'bogus'*"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void SortByQueryableWithAllowList_WhenSortIsBlankAndAllowedNameIsNotAProperty_ShouldThrowForTheAllowList(
        string? sort)
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        Action act = () => query.SortBy(sort, "name", "address.zip");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*'address.zip'*"));
    }

    [Fact]
    public void SortByWithAllowList_WhenSortIsBlankAndAllowedNameIsAmbiguous_ShouldThrowForTheAllowList()
    {
        // Arrange
        IEnumerable<CaseCollision> items = CreateCaseCollisions();

        // Act
        Action act = () => items.SortBy(null, "name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("allowedProperties"),
            thrown => thrown.Message.ShouldMatchWildcard("*more than one*"));
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenSortIsNullAndAllowListIsValid_ShouldReturnTheSameQuery()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy(null, "name", "address.city");

        // Assert
        result.ShouldBeSameAs(query);
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowedNameIsNotAProperty_ShouldThrowBeforeEnumeration()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name", "name", "bogus");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("allowedProperties");
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();
        string[] allowedProperties = null!;

        // Act
        Action act = () => people.SortBy("name", allowedProperties);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("allowedProperties");
    }

    [Fact]
    public void SortByWithAllowList_WhenAllowListHasABlankName_ShouldThrowArgumentException()
    {
        // Arrange
        IEnumerable<Person> people = CreatePeople();

        // Act
        Action act = () => people.SortBy("name", "name", " ");

        // Assert
        Should.Throw<ArgumentException>(act).ParamName.ShouldBe("allowedProperties");
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenPathIsAllowed_ShouldReturnASortedQuery()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        IQueryable<Person> result = query.SortBy("age desc, name", "Age", "Name");

        // Assert
        result.Select(person => person.Name).ShouldBe(new[] { "Bob", "Cid", "Ann", "Dan" });
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenPathIsNotAllowed_ShouldThrowArgumentExceptionListingTheAllowedNames()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();

        // Act
        Action act = () => query.SortBy("address.city", "name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*address.city*Allowed: name*"));
    }

    [Fact]
    public void SortByQueryableWithAllowList_WhenAllowListIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        IQueryable<Person> query = CreatePeople().AsQueryable();
        string[] allowedProperties = null!;

        // Act
        Action act = () => query.SortBy("name", allowedProperties);

        // Assert
        Should.Throw<ArgumentNullException>(act).ParamName.ShouldBe("allowedProperties");
    }

    [Theory]
    [InlineData("address")]
    [InlineData("tags")]
    [InlineData("other")]
    public void SortBy_WhenPropertyIsNotComparable_ShouldThrowArgumentException(string sort)
    {
        // Arrange
        IEnumerable<Sample> samples = CreateSamples();

        // Act
        Action act = () => samples.SortBy(sort);

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*not a sortable value*"));
    }

    [Theory]
    [InlineData("kind")]
    [InlineData("score")]
    [InlineData("id")]
    [InlineData("version")]
    [InlineData("duration")]
    [InlineData("address.city")]
    public void SortBy_WhenPropertyIsComparable_ShouldNotThrow(string sort)
    {
        // Arrange
        IEnumerable<Sample> samples = CreateSamples();

        // Act
        Action act = () => samples.SortBy(sort).ToList();

        // Assert
        Should.NotThrow(act);
    }

    [Fact]
    public void SortBy_WhenPropertyTypeIsComparableOnlyThroughItsBaseType_ShouldSortByIt()
    {
        // Arrange
        IEnumerable<Ranked> items = CreateRanked();

        // Act
        IEnumerable<Ranked> result = items.SortBy("rank");

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { "low", "high" });
    }

    [Fact]
    public void SortByQueryable_WhenPropertyTypeIsComparableOnlyThroughItsBaseType_ShouldSortByIt()
    {
        // Arrange
        IQueryable<Ranked> query = CreateRanked().AsQueryable();

        // Act
        IQueryable<Ranked> result = query.SortBy("rank desc");

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { "high", "low" });
    }

    [Fact]
    public void SortBy_WhenPropertyIsTypedObjectAndHoldsComparableValues_ShouldSortByThem()
    {
        // Arrange
        IEnumerable<Tagged> items = new List<Tagged>
        {
            new Tagged("two", 2),
            new Tagged("one", 1),
        };

        // Act
        IEnumerable<Tagged> result = items.SortBy("tag");

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { "one", "two" });
    }

    [Fact]
    public void SortByWithAllowList_WhenPropertyIsTypedObject_ShouldSortByIt()
    {
        // Arrange
        IQueryable<Tagged> query = new List<Tagged>
        {
            new Tagged("b", "beta"),
            new Tagged("a", "alpha"),
        }.AsQueryable();

        // Act
        IQueryable<Tagged> result = query.SortBy("-tag", "tag");

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { "b", "a" });
    }

    [Fact]
    public void SortBy_WhenNullablePropertyHasNulls_ShouldSortNullsFirst()
    {
        // Arrange
        IEnumerable<Sample> samples = CreateSamples();

        // Act
        IEnumerable<Sample> result = samples.SortBy("score");

        // Assert
        result.Select(sample => sample.Score).ShouldBe(new int?[] { null, 1, 2 });
    }

    [Fact]
    public void SortBy_WhenNestedNavigationIsNull_ShouldSortTheMissingValueFirst()
    {
        // Arrange
        IEnumerable<Contact> contacts = CreateContacts();

        // Act
        IEnumerable<Contact> result = contacts.SortBy("location.city");

        // Assert
        result.Select(contact => contact.Name).ShouldBe(new[] { "NoLocation", "Amman", "Cairo" });
    }

    [Fact]
    public void SortBy_WhenNestedNavigationIsNullAndSortIsDescending_ShouldSortTheMissingValueLast()
    {
        // Arrange
        IEnumerable<Contact> contacts = CreateContacts();

        // Act
        IEnumerable<Contact> result = contacts.SortBy("-location.city");

        // Assert
        result.Select(contact => contact.Name).ShouldBe(new[] { "Cairo", "Amman", "NoLocation" });
    }

    [Fact]
    public void SortBy_WhenNestedValueTypeIsBehindANullNavigation_ShouldLiftItToNullable()
    {
        // Arrange
        IEnumerable<Contact> contacts = CreateContacts();

        // Act
        IEnumerable<Contact> result = contacts.SortBy("location.floor desc");

        // Assert
        result.Select(contact => contact.Name).ShouldBe(new[] { "Amman", "Cairo", "NoLocation" });
    }

    [Fact]
    public void SortByQueryable_WhenNestedNavigationIsNull_ShouldGuardItWithAConditionalExpression()
    {
        // Arrange
        IQueryable<Contact> query = CreateContacts().AsQueryable();

        // Act
        IQueryable<Contact> result = query.SortBy("location.floor");

        // Assert
        result.Select(contact => contact.Name).ShouldBe(new[] { "NoLocation", "Cairo", "Amman" });
        result.Expression.ToString().ShouldContain("IIF", Case.Sensitive);
    }

    [Fact]
    public void SortBy_WhenPropertyIsHiddenWithNew_ShouldUseTheMostDerivedProperty()
    {
        // Arrange
        IEnumerable<DerivedItem> items = new List<DerivedItem>
        {
            new DerivedItem(baseId: 1, id: "b"),
            new DerivedItem(baseId: 2, id: "a"),
        };

        // Act
        IEnumerable<DerivedItem> result = items.SortBy("id");

        // Assert
        result.Select(item => item.Id).ShouldBe(new[] { "a", "b" });
    }

    [Theory]
    [InlineData("Name", "x", "y")]
    [InlineData("NAME", "y", "x")]
    public void SortBy_WhenPropertiesDifferOnlyByCase_ShouldPreferTheExactCase(
        string sort,
        string firstName,
        string secondName)
    {
        // Arrange
        IEnumerable<CaseCollision> items = new List<CaseCollision>
        {
            new CaseCollision(name: "y", upperName: "x"),
            new CaseCollision(name: "x", upperName: "y"),
        };

        // Act
        IEnumerable<CaseCollision> result = items.SortBy(sort);

        // Assert
        result.Select(item => item.Name).ShouldBe(new[] { firstName, secondName });
    }

    [Fact]
    public void SortBy_WhenPropertiesDifferOnlyByCaseAndNoneMatchesExactly_ShouldThrowArgumentException()
    {
        // Arrange
        IEnumerable<CaseCollision> items = new List<CaseCollision> { new CaseCollision("x", "y") };

        // Act
        Action act = () => items.SortBy("name");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*more than one*"));
    }

    [Fact]
    public void SortByQueryable_WhenElementTypeIsAnInterface_ShouldFindPropertiesOfBaseInterfaces()
    {
        // Arrange
        IQueryable<IEntity> query = new List<IEntity>
        {
            new Entity(1, "Bob"),
            new Entity(2, "Ann"),
        }.AsQueryable();

        // Act
        IQueryable<IEntity> result = query.SortBy("name");

        // Assert
        result.Select(entity => entity.Id).ShouldBe(new[] { 2, 1 });
    }

    [Fact]
    public void SortBy_WhenPropertyReturnsAReference_ShouldThrowArgumentException()
    {
        // Arrange: a ref-returning property has the by-ref type int&, which cannot be a sort key.
        Counter[] counters = { new Counter(2), new Counter(1) };

        // Act
        Action act = () => counters.SortBy("value");

        // Assert
        Should.Throw<ArgumentException>(act).ShouldSatisfyAllConditions(
            thrown => thrown.ParamName.ShouldBe("sort"),
            thrown => thrown.Message.ShouldMatchWildcard("*not a sortable value*"));
    }

    private static List<Person> CreatePeople()
    {
        return new List<Person>
        {
            new Person("Bob", 40, new Address("Cairo")),
            new Person("Ann", 30, new Address("Amman")),
            new Person("Dan", 30, new Address("Berlin")),
            new Person("Cid", 40, new Address("Dubai")),
        };
    }

    private sealed class Person
    {
        public Person(string name, int age, Address address)
        {
            Name = name;
            Age = age;
            Address = address;
        }

        public string Name { get; }

        public int Age { get; }

        public Address Address { get; }

        public string WriteOnly
        {
            set => _ = value;
        }

        internal string Secret => "hidden";

        public string this[int index] => $"{Name}{index}";
    }

    private static List<Sample> CreateSamples()
    {
        return new List<Sample>
        {
            new Sample(2, SampleKind.Second),
            new Sample(null, SampleKind.First),
            new Sample(1, SampleKind.Second),
        };
    }

    private static List<Contact> CreateContacts()
    {
        return new List<Contact>
        {
            new Contact("Cairo", new Location("Cairo", 1)),
            new Contact("NoLocation", null),
            new Contact("Amman", new Location("Amman", 3)),
        };
    }

    private sealed class Address
    {
        public Address(string city)
        {
            City = city;
        }

        public string City { get; }
    }

    private enum SampleKind
    {
        First,
        Second,
    }

    private sealed class Sample
    {
        public Sample(int? score, SampleKind kind)
        {
            Score = score;
            Kind = kind;
        }

        public int? Score { get; }

        public SampleKind Kind { get; }

        public Guid Id { get; } = Guid.NewGuid();

        public Version Version { get; } = new Version(1, 0);

        public TimeSpan Duration { get; } = TimeSpan.Zero;

        public Address Address { get; } = new Address("Amman");

        public List<string> Tags { get; } = new List<string>();

        public NotComparable Other { get; } = new NotComparable();
    }

    private sealed class NotComparable
    {
    }

    private static List<CaseCollision> CreateCaseCollisions()
    {
        return new List<CaseCollision>
        {
            new CaseCollision(name: "y", upperName: "x"),
            new CaseCollision(name: "x", upperName: "y"),
        };
    }

    private static List<Ranked> CreateRanked()
    {
        return new List<Ranked>
        {
            new Ranked("high", new SpecialLevel(2)),
            new Ranked("low", new SpecialLevel(1)),
        };
    }

    private class Level : IComparable<Level>
    {
        public Level(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public int CompareTo(Level? other)
        {
            return other is null ? 1 : Value.CompareTo(other.Value);
        }
    }

    private sealed class SpecialLevel : Level
    {
        public SpecialLevel(int value)
            : base(value)
        {
        }
    }

    private sealed class Ranked
    {
        public Ranked(string name, SpecialLevel rank)
        {
            Name = name;
            Rank = rank;
        }

        public string Name { get; }

        public SpecialLevel Rank { get; }
    }

    private sealed class Tagged
    {
        public Tagged(string name, object tag)
        {
            Name = name;
            Tag = tag;
        }

        public string Name { get; }

        public object Tag { get; }
    }

    private sealed class Contact
    {
        public Contact(string name, Location? location)
        {
            Name = name;
            Location = location;
        }

        public string Name { get; }

        public Location? Location { get; }
    }

    private sealed class Location
    {
        public Location(string city, int floor)
        {
            City = city;
            Floor = floor;
        }

        public string City { get; }

        public int Floor { get; }
    }

    private class BaseItem
    {
        public BaseItem(int id)
        {
            Id = id;
        }

        public int Id { get; }
    }

    private sealed class DerivedItem : BaseItem
    {
        public DerivedItem(int baseId, string id)
            : base(baseId)
        {
            Id = id;
        }

        public new string Id { get; }
    }

    private sealed class CaseCollision
    {
        public CaseCollision(string name, string upperName)
        {
            Name = name;
            NAME = upperName;
        }

        public string Name { get; }

        public string NAME { get; }
    }

    private interface INamed
    {
        public string Name { get; }
    }

    private interface IEntity : INamed
    {
        public int Id { get; }
    }

    private sealed class Entity : IEntity
    {
        public Entity(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; }

        public string Name { get; }
    }

    private sealed class Counter
    {
        private int _value;

        public Counter(int value)
        {
            _value = value;
        }

        public ref int Value => ref _value;
    }
}
