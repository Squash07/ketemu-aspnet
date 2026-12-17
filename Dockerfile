# Stage 1: build and publish the app
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY Ketemu.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish Ketemu.csproj -c Release -o /app --no-restore

# Stage 2: run it on the ASP.NET Core runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    TZ=Asia/Jakarta
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ketemu.dll"]
