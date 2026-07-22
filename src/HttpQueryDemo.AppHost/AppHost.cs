var builder = DistributedApplication.CreateBuilder(args);

// The QUERY API. Named "catalog-api" so service discovery can resolve it by name.
var api = builder.AddProject<Projects.HttpQueryDemo_Api>("catalog-api");

// The console client. It waits for the API to be healthy, then runs its
// scenarios once. Because it references the API, Aspire injects the resolved
// endpoint and service discovery wires "http://catalog-api" to the real URL.
builder.AddProject<Projects.HttpQueryDemo_Client>("catalog-client")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
