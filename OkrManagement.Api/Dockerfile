# The API image. Build from the repository root, which holds the shared build props:
#   docker build -f OkrManagement.Api/Dockerfile -t okr-api .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Project files first, so the restore layer is reused until a dependency changes.
COPY Directory.Build.props Directory.Packages.props ./
COPY OkrManagement.Api/OkrManagement.Api.csproj OkrManagement.Api/
COPY OkrManagement.Business/OkrManagement.Business.csproj OkrManagement.Business/
COPY OkrManagement.Common/OkrManagement.Common.csproj OkrManagement.Common/
COPY OkrManagement.Core/OkrManagement.Core.csproj OkrManagement.Core/
COPY OkrManagement.DataAccess/OkrManagement.DataAccess.csproj OkrManagement.DataAccess/
COPY OkrManagement.DataAccess.Postgres/OkrManagement.DataAccess.Postgres.csproj OkrManagement.DataAccess.Postgres/
COPY OkrManagement.Entity/OkrManagement.Entity.csproj OkrManagement.Entity/
COPY OkrManagement.ViewModel/OkrManagement.ViewModel.csproj OkrManagement.ViewModel/
RUN dotnet restore OkrManagement.Api/OkrManagement.Api.csproj

COPY . .
RUN dotnet publish OkrManagement.Api/OkrManagement.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# A place the non-root user may write, for the SQLite file when no PostgreSQL
# connection is given. Mount a volume here to keep it.
RUN mkdir /data && chown $APP_UID /data
VOLUME /data

COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__OkrManagementContext="Data Source=/data/okr.db"
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "OkrManagement.Api.dll"]
