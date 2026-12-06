FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CaixaMei.slnx ./
COPY src/CaixaMei.Domain/*.csproj src/CaixaMei.Domain/
COPY src/CaixaMei.Application/*.csproj src/CaixaMei.Application/
COPY src/CaixaMei.Infrastructure/*.csproj src/CaixaMei.Infrastructure/
COPY src/CaixaMei.Api/*.csproj src/CaixaMei.Api/
RUN dotnet restore src/CaixaMei.Api/CaixaMei.Api.csproj
COPY src/ src/
RUN dotnet publish src/CaixaMei.Api/CaixaMei.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "CaixaMei.Api.dll"]
