FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8084
ENV ASPNETCORE_HTTP_PORTS=8084
# Pre-create writable folders so named volumes inherit the app user's ownership.
RUN mkdir -p /var/lib/salongzodiak/images /home/app/.aspnet/DataProtection-Keys \
    && chown -R $APP_UID /var/lib/salongzodiak /home/app/.aspnet
USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["SalongZodiak.csproj", "nuget.config", "./"]
RUN dotnet restore "./SalongZodiak.csproj"
COPY . .
RUN dotnet build "./SalongZodiak.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./SalongZodiak.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SalongZodiak.dll"]
