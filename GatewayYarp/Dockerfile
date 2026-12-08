FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
USER root
RUN apt-get update \
	&& apt-get install -y --no-install-recommends curl \
	&& rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Directory.Build.props", "./"]
COPY ["GatewayYarp.API/GatewayYarp.API.csproj", "GatewayYarp.API/"]
COPY ["GatewayYarp.Infrastructure/GatewayYarp.Infrastructure.csproj", "GatewayYarp.Infrastructure/"]
COPY ["GatewayYarp.Shared/GatewayYarp.Shared.csproj", "GatewayYarp.Shared/"]
RUN dotnet restore "GatewayYarp.API/GatewayYarp.API.csproj"
COPY . .
WORKDIR /src/GatewayYarp.API
RUN dotnet publish "GatewayYarp.API.csproj" \
	--configuration $BUILD_CONFIGURATION \
	--no-restore \
	--output /app/publish \
	/p:UseAppHost=false

FROM runtime AS final
WORKDIR /app
COPY --from=build /app/publish .
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
	CMD curl --fail --silent http://127.0.0.1:8080/health || exit 1
ENTRYPOINT ["dotnet", "GatewayYarp.API.dll"]
