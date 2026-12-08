FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Tanuki.AcademicPerformance.WebAPI.csproj", "./"]
COPY ["Directory.Build.props", "./"]
RUN dotnet restore "Tanuki.AcademicPerformance.WebAPI.csproj"

COPY . .
RUN dotnet publish "Tanuki.AcademicPerformance.WebAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .

EXPOSE 8080

USER $APP_UID

ENTRYPOINT ["dotnet", "Tanuki.AcademicPerformance.WebAPI.dll"]
