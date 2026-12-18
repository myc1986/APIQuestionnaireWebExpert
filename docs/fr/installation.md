# Installation développeur
Installer le SDK stable 11.0.101 depuis https://dotnet.microsoft.com/fr-fr/download/dotnet/11.0. À la racine :
```sh
dotnet build modern/src/Expert.Domain
dotnet run --project modern/tests/Expert.Domain.Tests
```
Ce composant est une bibliothèque et ne possède pas d'interface utilisateur ni d'installeur autonome. Les applications consommatrices référenceront la version du package ou le SHA vérifié.
