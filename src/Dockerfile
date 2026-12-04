# Shared Dockerfile for every .NET service. Build from the repository root, e.g.:
#   docker build -f src/Dockerfile --build-arg PROJECT=src/Services/Identity/Identity.Api/Identity.Api.csproj --build-arg ASSEMBLY=Identity.Api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /repo
COPY Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet publish "$PROJECT" -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ARG ASSEMBLY
ENV APP_ASSEMBLY=${ASSEMBLY}.dll \
    ASPNETCORE_HTTP_PORTS=8080
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_ASSEMBLY\""]
