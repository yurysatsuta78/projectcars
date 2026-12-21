FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Auctions/ src/Services/Auctions/

RUN dotnet restore src/Services/Auctions/Auctions.WebApi/Auctions.WebApi.csproj
RUN dotnet publish src/Services/Auctions/Auctions.WebApi/Auctions.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "Auctions.WebApi.dll"]
