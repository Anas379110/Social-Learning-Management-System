FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY SocialLms.sln ./
COPY backend ./backend
RUN dotnet restore
RUN dotnet test --no-restore
RUN dotnet publish backend/SocialLms.Api -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8000
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8000} dotnet SocialLms.Api.dll"]
