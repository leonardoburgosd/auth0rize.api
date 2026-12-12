FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore Auth0rize.sln
RUN dotnet publish auth0rize.api/auth0rize.api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends postgresql-client \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
COPY --from=build /src/db.sql ./db.sql
COPY --from=build /src/sql ./sql
COPY --from=build /src/scripts/init-db.sh ./scripts/init-db.sh
COPY --from=build /src/scripts/docker-entrypoint.sh ./scripts/docker-entrypoint.sh
RUN chmod +x ./scripts/init-db.sh ./scripts/docker-entrypoint.sh

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:5000

EXPOSE 5000
ENTRYPOINT ["/app/scripts/docker-entrypoint.sh"]
CMD ["dotnet", "auth0rize.api.dll"]
