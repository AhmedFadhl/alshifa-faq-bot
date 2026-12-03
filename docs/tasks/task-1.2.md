# 📋 Subtask Specification: 1.2: Subtask 1.2: Core .NET 10 Grounding Engine, Groq/Gemini/Ollama Client & CLI

**Subtask ID:** `task-1.2` (1.2)  
**Parent Master Task:** `Master Task 1: Master Task 1: Al-Shifa Medical Center Arabic FAQ Bot (.NET 10 CLI)`  
**Technical Stack:** `Backend` | **Assigned Specialist:** ⚙️ Lead Backend Developer  
**Hierarchy Level:** Level 1 (Leaf Execution Task)  
**Execution Status:** ⏳ Pending  

---

## 1. 📌 Task Metadata & Explicit AST File Locks
The following files are strictly locked for this task. Developers are prohibited from editing files outside this perimeter:
- [`FaqModels.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Models/FaqModels.cs): Immutable records for FAQ document, LLM response, token usage, and eval results
- [`BotConfig.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Configuration/BotConfig.cs): .env and environment variable configuration loader for Groq, Gemini, and Ollama
- [`FaqRepository.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Services/FaqRepository.cs): Loads and validates data/faq.json with Arabic prompt formatting
- [`LlmClient.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Services/LlmClient.cs): Pure BCL HttpClient adapter for Groq, Gemini, and Ollama with retry & token usage parsing
- [`FaqBotService.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Services/FaqBotService.cs): Strict grounding prompt builder, <user_question> injection barrier, JSON/think-tag parser, and matched_faq_id guard
- [`EvalRunner.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Services/EvalRunner.cs): Runs the 5 mandatory test questions (3 in-FAQ, 2 out-of-FAQ), calculates token cost per 1,000 queries, and exports Markdown table
- [`Program.cs`](file:///home/aj/projects/argus/src/AlShifaFaqBot.Cli/Program.cs): UTF-8 Arabic Console entry point supporting interactive mode, --question, --eval, and --provider

### 🔎 Alex AST Verification Block
> [!NOTE]
> **Alex AST Verification Status:** Pre-execution AST exploration verified by Codebase Analyst Alex (`@codebase_analyst`).
> - Target perimeter: Locked to declared target files above.
> - Architecture layer: Aligns with implementation plan and system contracts.
> - Blast Radius: Verified and scoped to target component with zero downstream regressions.

---

## 2. 🎯 Architectural Context & Specific Objective
Implement immutable models, lightweight .env/environment configuration loader, FAQ repository with startup validation, unified ILlmClient supporting Groq (OpenAI-compatible), Google Gemini REST API, and local Ollama, strict JSON + matched_faq_id grounding engine with prompt-injection delimiters and refusal fallback including clinic phone number, interactive/single-question/--eval CLI, and Markdown/HTML-PDF report generator.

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

