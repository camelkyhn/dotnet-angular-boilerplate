# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:11.0.1 AS base
USER app
WORKDIR /app
EXPOSE 5002
EXPOSE 5001


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
WORKDIR /src
COPY ["Directory.Build.props", "."]
COPY ["Boilerplate.WebAPI/Boilerplate.WebAPI.csproj", "Boilerplate.WebAPI/"]
COPY ["Boilerplate.Business/Boilerplate.Business.csproj", "Boilerplate.Business/"]
COPY ["Boilerplate.Storage/Boilerplate.Storage.csproj", "Boilerplate.Storage/"]
COPY ["Boilerplate.Middleware/Boilerplate.Middleware.csproj", "Boilerplate.Middleware/"]
RUN dotnet restore "./Boilerplate.WebAPI/Boilerplate.WebAPI.csproj" --os linux -a $TARGETARCH
COPY . .
WORKDIR "/src/Boilerplate.WebAPI"
RUN dotnet build "./Boilerplate.WebAPI.csproj" -c $BUILD_CONFIGURATION --os linux -a $TARGETARCH --no-restore -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
RUN dotnet publish "./Boilerplate.WebAPI.csproj" -c $BUILD_CONFIGURATION --os linux -a $TARGETARCH --self-contained false --no-restore -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "Boilerplate.WebAPI.dll"]