using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace RPGEconomy.Analytics.Service.Interceptors;

public class GrpcRequestLoggingInterceptor : Interceptor
{
    private readonly ILogger<GrpcRequestLoggingInterceptor> _logger;

    public GrpcRequestLoggingInterceptor(ILogger<GrpcRequestLoggingInterceptor> logger)
        => _logger = logger;

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = Stopwatch.StartNew();
        LogStarted(context, "unary");

        try
        {
            var response = await continuation(request, context);
            LogCompleted(context, "unary", stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (RpcException ex)
        {
            LogRpcError(context, "unary", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
        catch (Exception ex)
        {
            LogUnexpectedError(context, "unary", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }

    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = Stopwatch.StartNew();
        LogStarted(context, "client-streaming");

        try
        {
            var response = await continuation(requestStream, context);
            LogCompleted(context, "client-streaming", stopwatch.ElapsedMilliseconds);
            return response;
        }
        catch (RpcException ex)
        {
            LogRpcError(context, "client-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
        catch (Exception ex)
        {
            LogUnexpectedError(context, "client-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }

    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = Stopwatch.StartNew();
        LogStarted(context, "server-streaming");

        try
        {
            await continuation(request, responseStream, context);
            LogCompleted(context, "server-streaming", stopwatch.ElapsedMilliseconds);
        }
        catch (RpcException ex)
        {
            LogRpcError(context, "server-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
        catch (Exception ex)
        {
            LogUnexpectedError(context, "server-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }

    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream,
        IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context,
        DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        var stopwatch = Stopwatch.StartNew();
        LogStarted(context, "duplex-streaming");

        try
        {
            await continuation(requestStream, responseStream, context);
            LogCompleted(context, "duplex-streaming", stopwatch.ElapsedMilliseconds);
        }
        catch (RpcException ex)
        {
            LogRpcError(context, "duplex-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
        catch (Exception ex)
        {
            LogUnexpectedError(context, "duplex-streaming", stopwatch.ElapsedMilliseconds, ex);
            throw;
        }
    }

    private void LogStarted(ServerCallContext context, string callType)
    {
        _logger.LogInformation(
            "gRPC {CallType} request started. Method={Method} Peer={Peer}",
            callType,
            context.Method,
            context.Peer);
    }

    private void LogCompleted(ServerCallContext context, string callType, long elapsedMilliseconds)
    {
        _logger.LogInformation(
            "gRPC {CallType} request completed. Method={Method} Peer={Peer} ElapsedMs={ElapsedMs}",
            callType,
            context.Method,
            context.Peer,
            elapsedMilliseconds);
    }

    private void LogRpcError(ServerCallContext context, string callType, long elapsedMilliseconds, RpcException ex)
    {
        _logger.LogWarning(
            ex,
            "gRPC {CallType} request failed. Method={Method} Peer={Peer} StatusCode={StatusCode} Detail={Detail} ElapsedMs={ElapsedMs}",
            callType,
            context.Method,
            context.Peer,
            ex.StatusCode,
            ex.Status.Detail,
            elapsedMilliseconds);
    }

    private void LogUnexpectedError(ServerCallContext context, string callType, long elapsedMilliseconds, Exception ex)
    {
        _logger.LogError(
            ex,
            "gRPC {CallType} request failed with an unexpected error. Method={Method} Peer={Peer} ElapsedMs={ElapsedMs}",
            callType,
            context.Method,
            context.Peer,
            elapsedMilliseconds);
    }
}
