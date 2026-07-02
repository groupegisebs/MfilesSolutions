(function () {
  "use strict";

  var uxConfig = null;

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

  function isModuleEnabled(moduleId) {
    if (!uxConfig || !uxConfig.modules) return true;
    return uxConfig.modules[moduleId] === true;
  }

  function applyModuleVisibility() {
    document.querySelectorAll("[data-module]").forEach(function (el) {
      var moduleId = el.getAttribute("data-module");
      var enabled = isModuleEnabled(moduleId);
      el.classList.toggle("hidden", !enabled);
    });

    var banner = document.getElementById("appDisabledBanner");
    if (uxConfig && uxConfig.applicationEnabled === false) {
      banner.classList.remove("hidden");
    } else {
      banner.classList.add("hidden");
    }
  }

  function renderConnectorTabs() {
    var tabs = document.getElementById("connectorTabs");
    tabs.innerHTML = "";
    var connectors = (uxConfig && uxConfig.enabledConnectors) || ["Imap"];

    connectors.forEach(function (connector, index) {
      var btn = document.createElement("button");
      btn.type = "button";
      btn.className = "tab" + (index === 0 ? " active" : "");
      btn.textContent = connector;
      btn.setAttribute("data-connector", connector);
      btn.addEventListener("click", function () {
        tabs.querySelectorAll(".tab").forEach(function (t) { t.classList.remove("active"); });
        btn.classList.add("active");
        document.querySelectorAll(".mailbox-form").forEach(function (form) {
          form.classList.toggle("hidden", form.getAttribute("data-connector") !== connector);
        });
      });
      tabs.appendChild(btn);
    });

    document.querySelectorAll(".mailbox-form").forEach(function (form) {
      var connector = form.getAttribute("data-connector");
      form.classList.toggle("hidden", connectors.indexOf(connector) === -1 || connector !== connectors[0]);
    });
  }

  async function renderConfigurator() {
    if (!isModuleEnabled("configurator_view")) return;

    var descriptors = await callExtension("EmailCapturePro_GetModuleDescriptors");
    var grid = document.getElementById("moduleGrid");
    grid.innerHTML = "";

    (descriptors || []).forEach(function (item) {
      var chip = document.createElement("div");
      chip.className = "module-chip " + (item.enabled ? "on" : "off");
      chip.innerHTML =
        "<span class=\"chip-category\">" + (item.category || "") + "</span>" +
        "<strong>" + (item.label || item.id) + "</strong>" +
        "<span class=\"chip-status\">" + (item.enabled ? "Actif" : "Inactif") + "</span>";
      grid.appendChild(chip);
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

  async function loadUxConfiguration() {
    uxConfig = await callExtension("EmailCapturePro_GetUxConfiguration");
    applyModuleVisibility();
    renderConnectorTabs();
    await renderConfigurator();
  }

  async function loadDashboard() {
    try {
      if (isModuleEnabled("dashboard")) {
        var summary = await callExtension("EmailCapturePro_GetDashboardSummary");
        if (!summary.disabled) {
          document.getElementById("statEmails").textContent = summary.emailsProcessedToday ?? 0;
          document.getElementById("statDocs").textContent = summary.documentsCreatedToday ?? 0;
          document.getElementById("statErrors").textContent = summary.errorsToday ?? 0;
          document.getElementById("statDuplicates").textContent = summary.duplicatesToday ?? 0;
        }
      }

      if (isModuleEnabled("mailboxes")) {
        var mailboxes = await callExtension("EmailCapturePro_GetMailboxes");
        var tbody = document.querySelector("#mailboxesTable tbody");
        tbody.innerHTML = "";
        var showActions = isModuleEnabled("manual_sync");

        (mailboxes || []).forEach(function (m) {
          var tr = document.createElement("tr");
          var actions = showActions
            ? '<button class="secondary" data-test="' + (m.Id || m.id) + '">Tester</button> ' +
              '<button class="secondary" data-sync="' + (m.Id || m.id) + '">Sync</button>'
            : "-";
          tr.innerHTML =
            "<td>" + (m.EmailAddress || m.emailAddress || "") + "</td>" +
            "<td>" + (m.Provider || m.provider || "Imap") + "</td>" +
            "<td>" + (m.ImapHost || m.imapHost || "-") + "</td>" +
            "<td>" + formatDate(m.LastSyncDate || m.lastSyncDate) + "</td>" +
            "<td>" + ((m.IsActive || m.isActive) ? "Actif" : "Inactif") + "</td>" +
            "<td>" + actions + "</td>";
          tbody.appendChild(tr);
        });

        if (showActions) {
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
        }
      }

      if (isModuleEnabled("processing_history")) {
        var jobs = await callExtension("EmailCapturePro_GetProcessingJobs");
        var jobsBody = document.querySelector("#jobsTable tbody");
        jobsBody.innerHTML = "";
        var showType = isModuleEnabled("classification");

        (jobs || []).forEach(function (j) {
          var tr = document.createElement("tr");
          tr.innerHTML =
            "<td>" + formatDate(j.CreatedAt || j.createdAt) + "</td>" +
            "<td>" + badge(j.Status || j.status) + "</td>" +
            "<td>" + (j.EmailSubject || j.emailSubject || "") + "</td>" +
            "<td>" + (j.AttachmentFileName || j.attachmentFileName || "") + "</td>" +
            "<td>" + (showType ? (j.DocumentType || j.documentType || "") : "-") + "</td>" +
            "<td>" + (j.MFilesObjectId || j.mFilesObjectId || "-") + "</td>";
          jobsBody.appendChild(tr);
        });
      }
    } catch (e) {
      document.getElementById("formMessage").textContent = e.message || String(e);
    }
  }

  function bindMailboxForm(formId) {
    var form = document.getElementById(formId);
    if (!form) return;

    form.addEventListener("submit", async function (ev) {
      ev.preventDefault();
      if (!isModuleEnabled("mailboxes")) {
        document.getElementById("formMessage").textContent = "Module boîtes mail désactivé.";
        return;
      }

      var provider = form.querySelector("[name=provider]").value;
      if ((uxConfig.enabledConnectors || []).indexOf(provider) === -1) {
        document.getElementById("formMessage").textContent = "Connecteur " + provider + " désactivé.";
        return;
      }

      var payload = {
        Provider: provider,
        EmailAddress: form.emailAddress.value,
        DisplayName: form.displayName.value || form.emailAddress.value,
        IsActive: true,
        PollingIntervalMinutes: 5
      };

      if (provider === "Imap") {
        payload.ImapHost = form.imapHost.value;
        payload.ImapPort = parseInt(form.imapPort.value, 10) || 993;
        payload.ImapUsername = form.imapUsername.value;
        payload.ImapPasswordEncrypted = form.imapPassword.value;
        payload.UseSsl = form.useSsl.checked;
      }

      try {
        var result = await callExtension("EmailCapturePro_SaveMailbox", JSON.stringify(payload));
        document.getElementById("formMessage").textContent = result.success
          ? "Boîte enregistrée."
          : (result.message || "Erreur");
        if (result.success) {
          form.reset();
          if (form.useSsl) form.useSsl.checked = true;
          if (form.imapPort) form.imapPort.value = 993;
        }
        await loadDashboard();
      } catch (e) {
        document.getElementById("formMessage").textContent = e.message || String(e);
      }
    });
  }

  document.getElementById("btnRefresh").addEventListener("click", loadDashboard);
  bindMailboxForm("mailboxFormImap");
  bindMailboxForm("mailboxFormGraph");
  bindMailboxForm("mailboxFormGmail");

  loadUxConfiguration().then(loadDashboard);
})();
