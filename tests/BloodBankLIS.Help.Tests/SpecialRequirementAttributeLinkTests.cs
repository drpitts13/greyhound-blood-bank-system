namespace BloodBankLIS.Help.Tests;

/// <summary>Special Requirements says where product attributes are added (end-user testing loop 3 tick 186).</summary>
public class SpecialRequirementAttributeLinkTests
{
    // TEST-BB-1520: the Related setup line links to Products, and the attribute picker carries a "Not listed?" link there.
    [Fact]
    public void AttributePicker_LinksToWhereAttributesAreAdded()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BloodBankLIS.slnx"))) dir = dir.Parent;
        var src = File.ReadAllText(Path.Combine(dir!.FullName, "src", "BloodBankLIS.Web", "Components", "Pages", "Admin", "AdminSpecialRequirements.razor"));
        Assert.Contains("<a href=\"/admin/products\">Product attributes</a>", src);
        Assert.Contains("data-attr-not-listed>Not listed? <a href=\"/admin/products\">Add a product attribute</a>", src);
    }
}
