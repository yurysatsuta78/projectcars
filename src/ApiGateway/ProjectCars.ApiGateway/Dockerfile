FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/ApiGateway/ProjectCars.ApiGateway/ProjectCars.ApiGateway.csproj src/ApiGateway/ProjectCars.ApiGateway/
RUN dotnet restore src/ApiGateway/ProjectCars.ApiGateway/ProjectCars.ApiGateway.csproj

COPY src/ApiGateway/ src/ApiGateway/
RUN dotnet publish src/ApiGateway/ProjectCars.ApiGateway/ProjectCars.ApiGateway.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "ProjectCars.ApiGateway.dll"]
