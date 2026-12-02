FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["PAGAMEXX.slnx", "./"]
COPY ["PAGAMEXX/PAGAMEXX.csproj", "PAGAMEXX/"]
RUN dotnet restore "./PAGAMEXX/PAGAMEXX.csproj"

COPY ["PAGAMEXX/", "PAGAMEXX/"]
WORKDIR "/src/PAGAMEXX"
RUN dotnet build "./PAGAMEXX.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "./PAGAMEXX.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "PAGAMEXX.dll"]
