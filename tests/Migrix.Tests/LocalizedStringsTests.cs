using FluentAssertions;
using Migrix.Shared.Helpers;
using Migrix.Shared.Localization;
using Migrix.Domain.Enums;

namespace Migrix.Tests;

public sealed class LocalizedStringsTests
{
    [Fact]
    public void Get_ReturnsArabicMessage_WhenCultureIsArabic()
    {
        LocalizedStrings.SetCulture("ar-SA");

        LocalizedStrings.Get("ErrTableNameRequired").Should().Be("اسم الجدول مطلوب.");
    }

    [Fact]
    public void Get_ReturnsEnglishMessage_WhenCultureIsEnglish()
    {
        LocalizedStrings.SetCulture("en-US");

        LocalizedStrings.Get("ErrTableNameRequired").Should().Be("Table name is required.");
    }

    [Fact]
    public void SqlIdentifierHelper_UsesCurrentCulture()
    {
        LocalizedStrings.SetCulture("ar-SA");
        var arabic = Assert.Throws<ArgumentException>(() =>
            SqlIdentifierHelper.GetQualifiedTableName("", DatabaseProvider.SqlServer));
        arabic.Message.Should().StartWith("اسم الجدول مطلوب.");

        LocalizedStrings.SetCulture("en-US");
        var english = Assert.Throws<ArgumentException>(() =>
            SqlIdentifierHelper.GetQualifiedTableName("", DatabaseProvider.SqlServer));
        english.Message.Should().StartWith("Table name is required.");
    }
}
