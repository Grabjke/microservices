FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["FileService.Web/FileService.Web.csproj", "FileService.Web/"]
COPY ["FileService.Core/FileService.Core.csproj", "FileService.Core/"]
COPY ["FileService.Contracts/FileService.Contracts.csproj", "FileService.Contracts/"]
COPY ["FileService.Domain/FileService.Domain.csproj", "FileService.Domain/"]
COPY ["FileService.Infrastructure.Postgres/FileService.Infrastructure.Postgres.csproj", "FileService.Infrastructure.Postgres/"]
COPY ["FileService.Infrastructure.S3/FileService.Infrastructure.S3.csproj", "FileService.Infrastructure.S3/"]
# Credentials for the private "github" NuGet feed are passed as a BuildKit secret,
# so the PAT never ends up in an image layer.
# Build with:  docker build --secret id=nugetconfig,src=$HOME/.nuget/NuGet/NuGet.Config .
RUN --mount=type=secret,id=nugetconfig,target=/root/.nuget/NuGet/NuGet.Config \
    dotnet restore "FileService.Web/FileService.Web.csproj"
COPY . .
WORKDIR "/src/FileService.Web"
RUN dotnet build "FileService.Web.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "FileService.Web.csproj" -c $BUILD_CONFIGURATION --no-restore -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "FileService.Web.dll"]
