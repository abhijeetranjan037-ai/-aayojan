## Summary
<!-- Describe what this PR changes and why. -->

## Type of Change
- [ ] `feat`: New feature
- [ ] `fix`: Bug fix
- [ ] `docs`: Documentation update
- [ ] `test`: Unit/integration tests
- [ ] `ci`: CI/CD workflow change
- [ ] `refactor`: Code refactoring

## Checklist
- [ ] Code follows Clean Architecture boundaries (`Domain` -> `Application` -> `Infrastructure` -> `API`)
- [ ] Every new/modified endpoint has `[Authorize(Roles = ...)]` or explicit `[AllowAnonymous]` justification
- [ ] No secrets or `appsettings.Development.json` committed
- [ ] `dotnet build Aayojan.sln` and `dotnet test Aayojan.sln` pass
- [ ] `cd frontend && npm run build` passes (if frontend touched)
- [ ] `README.md` / `/docs` updated if applicable
