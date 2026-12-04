using System.Linq;
using System.Threading.Tasks;
using Ac.Desktop.ViewModels.Editors.Attributes;
using Ac.Desktop.ViewModels.Editors.ConnectionTypes;
using Ac.Desktop.ViewModels.Tests.Support;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Xunit;

namespace Ac.Desktop.ViewModels.Tests
{
    public class TypesAndAttributesScreenTests
    {
        [Fact]
        public async Task A_connection_type_is_saved_with_its_rule_and_attributes()
        {
            TestApp app = new TestApp();
            ConnectionTypesViewModel types = new ConnectionTypesViewModel(app.Workspace, app.Messages);
            types.Refresh();

            types.NewCommand.Execute(null);
            types.Name = "Part Of";
            types.Rule = "a:Body";
            types.Attributes.Single(choice => choice.Id == BuiltInAttributes.Transitive.Value).IsSelected = true;
            await types.SaveCommand.ExecuteAsync();

            ConnectionType saved = app.Repository.Stored.FindConnectionType("Part Of")!;
            Assert.Equal("a:Body", saved.Rule);
            Assert.Equal(new[] { BuiltInAttributes.Transitive }, saved.AttributeIds);
        }

        [Fact]
        public async Task A_rule_that_does_not_parse_is_refused_with_the_column()
        {
            TestApp app = new TestApp();
            ConnectionTypesViewModel types = new ConnectionTypesViewModel(app.Workspace, app.Messages);
            types.Refresh();

            types.NewCommand.Execute(null);
            types.Name = "Reflective";
            types.Rule = "A == B";
            await types.SaveCommand.ExecuteAsync();

            string error = Assert.Single(app.Messages.Errors);
            Assert.StartsWith("The rule of 'Reflective' does not parse: Column 1: Unknown endpoint 'A'", error, System.StringComparison.Ordinal);
            Assert.Null(app.Repository.Stored.FindConnectionType("Reflective"));
        }

        [Fact]
        public void A_connection_type_shows_its_attributes_checked()
        {
            TestApp app = new TestApp();
            ConnectionTypesViewModel types = new ConnectionTypesViewModel(app.Workspace, app.Messages);
            types.Refresh();

            TestApp.Select(types, "Is Brother");

            Assert.Equal(new[] { "Transitive", "Symmetric" }, types.Attributes.Where(choice => choice.IsSelected).Select(choice => choice.Name));
            Assert.Equal(HumanVanGogh.BrotherRule, types.Rule);
        }

        [Fact]
        public async Task A_connection_type_in_use_is_not_deleted()
        {
            TestApp app = new TestApp();
            ConnectionTypesViewModel types = new ConnectionTypesViewModel(app.Workspace, app.Messages);
            types.Refresh();
            TestApp.Select(types, "Have A");

            await types.DeleteCommand.ExecuteAsync();

            Assert.Equal(new[] { "Connection type 'Have A' is used by a connection." }, app.Messages.Errors);
        }

        [Fact]
        public void Built_in_attributes_are_read_only()
        {
            TestApp app = new TestApp();
            AttributesViewModel attributes = new AttributesViewModel(app.Workspace, app.Messages);
            attributes.Refresh();

            TestApp.Select(attributes, "Transitive");

            Assert.True(attributes.IsBuiltIn);
            Assert.False(attributes.IsEditable);
            Assert.False(attributes.SaveCommand.CanExecute(null));
            Assert.False(attributes.DeleteCommand.CanExecute(null));
            Assert.Equal("built-in", attributes.SelectedItem?.Detail);
        }

        [Fact]
        public async Task A_user_attribute_is_added_after_the_built_in_ones_and_can_be_deleted()
        {
            TestApp app = new TestApp();
            AttributesViewModel attributes = new AttributesViewModel(app.Workspace, app.Messages);
            attributes.Refresh();

            attributes.NewCommand.Execute(null);
            Assert.True(attributes.IsEditable);
            attributes.Name = "Wisdom";
            await attributes.SaveCommand.ExecuteAsync();

            AttributeDescription wisdom = app.Repository.Stored.FindAttribute("Wisdom")!;
            Assert.Equal(13, wisdom.Id.Value);
            Assert.True(attributes.DeleteCommand.CanExecute(null));

            await attributes.DeleteCommand.ExecuteAsync();
            Assert.Null(app.Repository.Stored.FindAttribute("Wisdom"));
        }
    }
}
