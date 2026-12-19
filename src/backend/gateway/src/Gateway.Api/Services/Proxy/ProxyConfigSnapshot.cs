using Yarp.ReverseProxy.Configuration;

namespace Gateway.Api.Services.Proxy;

public sealed record ProxyConfigSnapshot(IReadOnlyList<RouteConfig> Routes, IReadOnlyList<ClusterConfig> Clusters);
