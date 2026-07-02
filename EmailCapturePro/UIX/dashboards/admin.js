(function () {
  "use strict";

  function getShellFrame() {
    if (window.MFiles && window.MFiles.CurrentShellFrame) {
      return window.MFiles.CurrentShellFrame;
    }
    return null;
  }

  function callExtension(methodName, input) {
    return new Promise(function (resolve, reject) {
      var shellFrame = getShellFrame();
      if (!shellFrame) {
        reject(new Error("Contexte M-Files indisponible. Ouvrez ce dashboard depuis M-Files Desktop ou Web."));
        return;
      }

      shellFrame.Vault.VaultExtensionMethodOperations.ExecuteVaultExtensionMethod(
        methodName,
        input || "",
        function (result) {
          try {
            resolve(JSON.parse(result));
          } catch (e) {
            resolve(result);
          }
        },
        function (err) {
          reject(err);
        }
      );
    });
  }

  function formatDate(value) {
    if (!value) return "-";
    try {
      return new Date(value).toLocaleString();
    } catch (e) {
      return value;
    }
  }

  function badge(status) {
    var cls = "warn";
    if (status === "Completed") cls = "ok";
    if (status === "Failed") cls = "err";
    return '<span class="badge ' + cls + '">' + status + "</span>";
  }

  async function loadDashboard() {
    try {
      var summary = await callExtension("EmailCapturePro_GetDashboardSummary");
      document.getElementById("statEmails").textContent = summary.emailsProcessedToday ?? 0;
      document.getElementById("statDocs").textContent = summary.documentsCreatedToday ?? 0;
      document.getElementById("statErrors").textContent = summary.errorsToday ?? 0;
      document.getElementById("statDuplicates").textContent = summary.duplicatesToday ?? 0;

      var mailboxes = await callExtension("EmailCapturePro_GetMailboxes");
      var tbody = document.querySelector("#mailboxesTable tbody");
      tbody.innerHTML = "";

      (mailboxes || []).forEach(function (m) {
        var tr = document.createElement("tr");
        tr.innerHTML =
          "<td>" + (m.EmailAddress || m.emailAddress || "") + "</td>" +
          "<td>" + (m.ImapHost || m.imapHost || "") + "</td>" +
          "<td>" + formatDate(m.LastSyncDate || m.lastSyncDate) + "</td>" +
          "<td>" + ((m.IsActive || m.isActive) ? "Actif" : "Inactif") + "</td>" +
          '<td><button class="secondary" data-test="' + (m.Id || m.id) + '">Tester</button> ' +
          '<button class="secondary" data-sync="' + (m.Id || m.id) + '">Sync</button></td>';
        tbody.appendChild(tr);
      });

      tbody.querySelectorAll("[data-test]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
          var id = btn.getAttribute("data-test");
          var result = await callExtension("EmailCapturePro_TestMailboxConnection", id);
          alert(result.message || (result.success ? "Connexion OK" : "Échec"));
        });
      });

      tbody.querySelectorAll("[data-sync]").forEach(function (btn) {
        btn.addEventListener("click", async function () {
          var id = btn.getAttribute("data-sync");
          await callExtension("EmailCapturePro_SyncMailboxNow", id);
          await loadDashboard();
        });
      });

      var jobs = await callExtension("EmailCapturePro_GetProcessingJobs");
      var jobsBody = document.querySelector("#jobsTable tbody");
      jobsBody.innerHTML = "";

      (jobs || []).forEach(function (j) {
        var tr = document.createElement("tr");
        tr.innerHTML =
          "<td>" + formatDate(j.CreatedAt || j.createdAt) + "</td>" +
          "<td>" + badge(j.Status || j.status) + "</td>" +
          "<td>" + (j.EmailSubject || j.emailSubject || "") + "</td>" +
          "<td>" + (j.AttachmentFileName || j.attachmentFileName || "") + "</td>" +
          "<td>" + (j.DocumentType || j.documentType || "") + "</td>" +
          "<td>" + (j.MFilesObjectId || j.mFilesObjectId || "-") + "</td>";
        jobsBody.appendChild(tr);
      });
    } catch (e) {
      document.getElementById("formMessage").textContent = e.message || String(e);
    }
  }

  document.getElementById("btnRefresh").addEventListener("click", loadDashboard);

  document.getElementById("mailboxForm").addEventListener("submit", async function (ev) {
    ev.preventDefault();
    var form = ev.target;
    var payload = {
      EmailAddress: form.emailAddress.value,
      DisplayName: form.displayName.value || form.emailAddress.value,
      ImapHost: form.imapHost.value,
      ImapPort: parseInt(form.imapPort.value, 10) || 993,
      ImapUsername: form.imapUsername.value,
      ImapPasswordEncrypted: form.imapPassword.value,
      UseSsl: form.useSsl.checked,
      IsActive: true,
      PollingIntervalMinutes: 5
    };

    try {
      var result = await callExtension("EmailCapturePro_SaveMailbox", JSON.stringify(payload));
      document.getElementById("formMessage").textContent = result.success
        ? "Boîte enregistrée."
        : (result.message || "Erreur");
      form.reset();
      form.useSsl.checked = true;
      form.imapPort.value = 993;
      await loadDashboard();
    } catch (e) {
      document.getElementById("formMessage").textContent = e.message || String(e);
    }
  });

  loadDashboard();
})();
