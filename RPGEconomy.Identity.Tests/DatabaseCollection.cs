using RPGEconomy.Testing;

namespace RPGEconomy.Identity.Tests;

[CollectionDefinition(IntegrationTestCollection.Database)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
}
