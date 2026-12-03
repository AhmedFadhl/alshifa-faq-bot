# 📋 Subtask Specification: 1.1: Subtask 1.1: Solution Scaffold & Al-Shifa Arabic FAQ Knowledge Base

**Subtask ID:** `task-1.1` (1.1)  
**Parent Master Task:** `Master Task 1: Master Task 1: Al-Shifa Medical Center Arabic FAQ Bot (.NET 10 CLI)`  
**Technical Stack:** `Backend` | **Assigned Specialist:** ⚙️ Lead Backend Developer  
**Hierarchy Level:** Level 1 (Leaf Execution Task)  
**Execution Status:** ⏳ Pending  

---

## 1. 📌 Task Metadata & Explicit AST File Locks
The following files are strictly locked for this task. Developers are prohibited from editing files outside this perimeter:
- [`AlShifaFaqBot.sln`](file:///home/aj/projects/argus/AlShifaFaqBot.sln): Solution file linking CLI and xUnit test projects
- [`AlShifaFaqBot.Cli.csproj`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/AlShifaFaqBot.Cli.csproj): .NET 10 Console CLI project file copying data/faq.json to output
- [`faq.json`](file:///home/aj/projects/argus/data/faq.json): 12+ Arabic FAQ entries and center metadata (phone, address, hours)
- [`.env.example`](file:///home/aj/projects/argus/.env.example): Sample environment configuration for Groq, Gemini, and Ollama
- [`.gitignore`](file:///home/aj/projects/argus/.gitignore): Ignore bin, obj, .env, and IDE artifacts

### 🔎 Alex AST Verification Block
> [!NOTE]
> **Alex AST Verification Status:** Pre-execution AST exploration verified by Codebase Analyst Alex (`@codebase_analyst`).
> - Target perimeter: Locked to declared target files above.
> - Architecture layer: Aligns with implementation plan and system contracts.
> - Blast Radius: Verified and scoped to target component with zero downstream regressions.

---

## 2. 🎯 Architectural Context & Specific Objective
Create /home/aj/projects/alshifa-faq-bot solution (AlShifaFaqBot.sln), src/AlShifaFaqBot.Cli/AlShifaFaqBot.Cli.csproj, tests/AlShifaFaqBot.Tests/AlShifaFaqBot.Tests.csproj, .gitignore, .env.example, and data/faq.json with 12 Arabic Q&As covering working hours, Sana'a address, contact phone, departments, consultation fees, lab/ultrasound, appointments, emergency, and insurance.

---

## 3. 🧠 Data Schemas & Precise DTO Contracts
No modifications to data schemas or DTO contracts for this task.

---

## 4. ⚙️ Step-by-Step Implementation Flow & Developer Guidance
1. Execute architectural and functional requirements with zero defects.
2. Ensure backwards compatibility and preserve existing stable functionality.

---

## 5. 🛡️ Security Perimeter, STRIDE Threat Mitigation & RBAC
- **STRIDE Threat Modeling:**
  * *Tampering:* Validate all inputs against injection vulnerabilities and enforce boundary constraints.
  * *Information Disclosure:* Sensitive payload fields must be protected and never leaked in logs.
- **RBAC Matrix:**
  * Ensure caller identity is verified and authorized according to role permissions.

---

## 6. ⚠️ Boundary Conditions, Failure Traps & Edge Cases
- **Trap 1:** Handle connection dropouts, concurrency races, and resource unavailability safely.
- **Trap 2:** Verify boundary conditions, null/undefined payloads, and corrupted inputs.
- **Trap 3:** Ensure idempotency on retries and handle rollbacks gracefully.

---

## 7. 🚀 Performance Latency SLAs & Scalability
- **Query Latency:** Target Latency SLA < 150ms for synchronous operations.
- **Concurrency:** Optimize indexed lookups; eliminate Full Table Scans and N+1 query patterns.

---

## 8. 🛡️ QA & Security 5-Gate Review Protocol (Strict Developer DoD Prohibition)
> [!IMPORTANT]
> **Zero Developer Self-DoD / Self-Testing:**
> In accordance with Invariant 12 of Sora MCP-First Protocol v2.4, the Definition of Done (DoD) is strictly excised from developer duties. Developers must NEVER perform self-validation, assert DoD completeness, or sign off on test suites.
> 
> All verification, automated regression testing, STRIDE security audit, and acceptance criteria validation are conducted exclusively through the **5-Gate Post-Code Submission Review Pipeline** by QA and Security Specialists:
> - **Gate 1: Architectural Integrity Review** — Marcus (`@software_architect`)
> - **Gate 2: STRIDE Security & RBAC Audit** — Maya (`@security_qa`)
> - **Gate 3: Automated Unit Testing Gate** — Automated Test Runner (`/tests/unit`)
> - **Gate 4: Dynamic Platform-Aware QA Gate** — Omar / Zaid (`@frontend_qa_tester` / `@backend_benchmark_engineer`)
> - **Gate 5: Checkpoint Commit & Incremental Graphify AST Sync** — Sora Review Gateway

