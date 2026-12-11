FROM mcr.microsoft.com/dotnet/aspnet:11.0.1 AS base
USER app
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
WORKDIR /src
COPY ["Directory.Build.props", "."]
COPY ["Boilerplate.Worker/Boilerplate.Worker.csproj", "Boilerplate.Worker/"]
COPY ["Boilerplate.Business/Boilerplate.Business.csproj", "Boilerplate.Business/"]
COPY ["Boilerplate.Storage/Boilerplate.Storage.csproj", "Boilerplate.Storage/"]
COPY ["Boilerplate.Middleware/Boilerplate.Middleware.csproj", "Boilerplate.Middleware/"]
RUN dotnet restore "./Boilerplate.Worker/Boilerplate.Worker.csproj" --os linux -a $TARGETARCH
COPY . .
WORKDIR "/src/Boilerplate.Worker"
RUN dotnet build "./Boilerplate.Worker.csproj" -c $BUILD_CONFIGURATION --os linux -a $TARGETARCH --no-restore -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
RUN dotnet publish "./Boilerplate.Worker.csproj" -c $BUILD_CONFIGURATION --os linux -a $TARGETARCH --self-contained false --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Boilerplate.Worker.dll"]