(function ($) {
  function fieldErrorNode(form, key) {
    return form.querySelector('[data-field-error="' + key + '"]');
  }

  function setFieldError(form, key, message) {
    var node = fieldErrorNode(form, key);
    var input = form.querySelector('[name="' + key + '"]');
    if (node) {
      node.hidden = !message;
      node.textContent = message || "";
    }
    if (input) {
      input.setAttribute("aria-invalid", message ? "true" : "false");
    }
  }

  function formCard(form) {
    return form.closest(".bp-auth-card, [data-form-card]") || form.parentElement;
  }

  function setFormError(form, message) {
    var scope = formCard(form);
    var node = form.querySelector("[data-form-error]") || (scope ? scope.querySelector("[data-form-error]") : null);
    if (!node) {
      return;
    }
    node.hidden = !message;
    node.textContent = message || "";
  }

  function clearErrors(form) {
    form.querySelectorAll("[data-field-error]").forEach(function (node) {
      node.hidden = true;
      node.textContent = "";
    });
    form.querySelectorAll("[aria-invalid]").forEach(function (input) {
      input.setAttribute("aria-invalid", "false");
    });
    setFormError(form, "");
  }

  function hasFieldSuffix(name, suffix) {
    return name === suffix || name.slice(-(suffix.length + 1)) === "." + suffix;
  }

  function requiredMessage(input) {
    var explicit = input.getAttribute("data-required-message");
    if (explicit) {
      return explicit;
    }
    var name = input.name || "";
    var label = input.id ? formLabel(input) : "";
    if (hasFieldSuffix(name, "Username")) {
      return "Enter your username.";
    }
    if (hasFieldSuffix(name, "CurrentPassword")) {
      return "Enter your current password.";
    }
    if (hasFieldSuffix(name, "NewPassword")) {
      return "Enter a new password.";
    }
    if (hasFieldSuffix(name, "Password")) {
      return "Enter your password.";
    }
    if (hasFieldSuffix(name, "ConfirmPassword")) {
      return "Confirm your password.";
    }
    if (hasFieldSuffix(name, "Email")) {
      return "Enter your email address.";
    }
    if (hasFieldSuffix(name, "PhoneNumber")) {
      return "Enter your mobile phone number.";
    }
    if (hasFieldSuffix(name, "Code")) {
      return "Enter the verification code.";
    }
    if (hasFieldSuffix(name, "Name")) {
      return "Enter your full name.";
    }
    return label ? "Enter " + label.toLowerCase() + "." : "This field is required.";
  }

  function formLabel(input) {
    var label = input.form ? input.form.querySelector('label[for="' + input.id + '"]') : null;
    return label ? label.textContent.trim() : "";
  }

  function validateForm(form, submitter) {
    var valid = true;
    var validateOnly = submitter ? submitter.getAttribute("data-validate-fields") : null;
    var allowedFields = validateOnly
      ? validateOnly.split(",").map(function (item) { return item.trim(); }).filter(Boolean)
      : null;

    form.querySelectorAll("input, textarea, select").forEach(function (input) {
      if (!input.name || input.type === "hidden" || input.type === "radio" || input.type === "checkbox" || input.disabled) {
        return;
      }
      if (allowedFields && allowedFields.indexOf(input.name) === -1) {
        return;
      }

      var value = (input.value || "").trim();
      var isRequired = input.required || input.hasAttribute("data-val-required");
      if (isRequired && !value) {
        setFieldError(form, input.name, requiredMessage(input));
        valid = false;
        return;
      }
      if (hasFieldSuffix(input.name, "Email") && value && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
        setFieldError(form, input.name, "Enter a valid email address.");
        valid = false;
      }
      if ((input.hasAttribute("data-phone-e164") || hasFieldSuffix(input.name, "PhoneNumber"))
          && value
          && !/^\+[1-9][0-9]{7,14}$/.test(value.replace(/[\s\-\(\)]/g, ""))) {
        setFieldError(form, input.name, "Enter a mobile number in E.164 format, for example +61412345678.");
        valid = false;
      }
      if (input.autocomplete === "new-password" && !hasFieldSuffix(input.name, "ConfirmPassword") && value && value.length < 8) {
        setFieldError(form, input.name, "Use at least 8 characters.");
        valid = false;
      }
    });

    if (!allowedFields) {
      var password = form.querySelector('[name$=".NewPassword"], [name="Input.Password"]');
      var confirm = form.querySelector('[name$=".ConfirmPassword"], [name="Input.ConfirmPassword"]');
      if (password && confirm && confirm.value && password.value !== confirm.value) {
        setFieldError(form, confirm.name, "Passwords do not match.");
        valid = false;
      }
    }

    return valid;
  }

  function safeNavigate(url) {
    if (!url) {
      return;
    }
    if (url.indexOf("~/") === 0) {
      url = url.substring(1);
    }
    var next;
    try {
      next = new URL(url, window.location.href);
    } catch (error) {
      return;
    }
    if (next.protocol !== "http:" && next.protocol !== "https:") {
      return;
    }
    window.location.assign(next.href);
  }

  function applyErrors(form, payload) {
    clearErrors(form);
    var errors = payload && payload.errors ? payload.errors : {};
    var unhandled = [];
    Object.keys(errors).forEach(function (key) {
      var messages = errors[key] || [];
      if (!messages.length) {
        return;
      }
      if (fieldErrorNode(form, key)) {
        setFieldError(form, key, messages[0]);
      } else {
        unhandled.push(messages[0]);
      }
    });
    var formErrors = payload && payload.formErrors ? payload.formErrors.slice() : [];
    unhandled.forEach(function (msg) {
      formErrors.push(msg);
    });
    if (formErrors.length) {
      setFormError(form, formErrors.join(" "));
    }
  }

  function showCompleted(form, message) {
    var card = formCard(form);
    var status = card ? card.querySelector("[data-auth-status]") : null;
    if (status) {
      status.hidden = true;
    }
    var success = card ? card.querySelector("[data-auth-success]") : null;
    if (success) {
      success.hidden = false;
      var text = success.querySelector("[data-auth-success-text]");
      if (text) {
        text.textContent = message || "";
      }
    }
    var completedActions = card ? card.querySelector("[data-auth-completed-actions]") : null;
    if (completedActions) {
      completedActions.hidden = false;
    }
    var hideNodes = card ? card.querySelectorAll("[data-hide-on-complete]") : [];
    if (hideNodes.length) {
      hideNodes.forEach(function (node) {
        node.hidden = true;
      });
    } else {
      form.hidden = true;
    }
    setRegisterStep(card, 2);
  }

  function setRegisterStep(card, step) {
    if (!card) {
      return;
    }
    var stepper = card.querySelector("[data-register-stepper]");
    if (!stepper) {
      return;
    }
    stepper.setAttribute("data-current-step", String(step));
    stepper.querySelectorAll("[data-step]").forEach(function (item) {
      var itemStep = parseInt(item.getAttribute("data-step") || "0", 10);
      item.classList.toggle("is-complete", itemStep < step);
      item.classList.toggle("is-current", itemStep === step);
    });
    var heading = card.querySelector(".bp-auth-card-head h2");
    var lead = card.querySelector("[data-register-lead]");
    if (heading && step === 2) {
      heading.textContent = "Confirm your email";
    }
    if (lead && step === 2) {
      lead.textContent = "Open the confirmation link we sent. The link stays valid for 24 hours.";
    }
  }

  function showStatus(form, message) {
    var card = formCard(form);
    var status = card ? card.querySelector("[data-auth-status]") : null;
    if (!status) {
      return;
    }
    status.hidden = !message;
    var text = status.querySelector("[data-auth-status-text]");
    if (text) {
      text.textContent = message || "";
    }
  }

  function startResendTimer(button, seconds) {
    if (!button) {
      return;
    }
    if (button._resendTimer) {
      window.clearTimeout(button._resendTimer);
      button._resendTimer = null;
    }
    var defaultLabel = button.getAttribute("data-resend-label") || "Resend code";
    var remaining = Math.max(0, seconds | 0);
    button.setAttribute("data-resend-remaining", String(remaining));
    var container = button.closest("[data-resend-scope]") || button.parentElement;
    var status = container ? container.querySelector("[data-resend-status]") : null;

    function render() {
      button.setAttribute("data-resend-remaining", String(remaining));
      if (remaining <= 0) {
        button.disabled = false;
        button.textContent = defaultLabel;
        if (status) {
          status.hidden = true;
          status.textContent = "";
        }
        button._resendTimer = null;
        return;
      }
      button.disabled = true;
      button.textContent = "Resend code in " + remaining + "s";
      if (status) {
        status.hidden = false;
        status.textContent = "You can request another code in " + remaining + " seconds.";
      }
      remaining -= 1;
      button._resendTimer = window.setTimeout(render, 1000);
    }

    render();
  }

  function postForm(form, submitter) {
    var data = new FormData(form);
    if (submitter && submitter.name) {
      data.set(submitter.name, submitter.value);
    }

    var action = form.getAttribute("action") || window.location.href;
    if (submitter && submitter.getAttribute("formaction")) {
      action = submitter.getAttribute("formaction");
    }

    return $.ajax({
      url: action,
      method: "POST",
      data: data,
      processData: false,
      contentType: false,
      headers: {
        "X-Requested-With": "XMLHttpRequest",
        Accept: "application/json"
      }
    });
  }

  function bindForms() {
    $("form").each(function () {
      var form = this;
      var method = (form.getAttribute("method") || "get").toLowerCase();
      if (method !== "post") {
        return;
      }
      if (!form.hasAttribute("data-ajax-form")
          && !form.querySelector("[data-field-error], [data-auth-success], [data-resend]")) {
        return;
      }

      form.setAttribute("novalidate", "novalidate");
      form.setAttribute("data-auth-form", "true");

      $(form).on("submit", function (event) {
        var submitter = event.originalEvent && event.originalEvent.submitter;
        var isCancel = submitter && (submitter.value === "cancel" || submitter.getAttribute("data-skip-ajax") === "true");
        if (isCancel) {
          return;
        }

        event.preventDefault();
        clearErrors(form);

        var isResend = submitter && submitter.hasAttribute("data-resend");
        if (isResend && submitter.disabled) {
          return;
        }

        if (isResend) {
          if (submitter.hasAttribute("data-validate-fields") && !validateForm(form, submitter)) {
            return;
          }
        } else if (!validateForm(form, submitter)) {
          return;
        }

        var resendTarget = (submitter && submitter.hasAttribute("data-resend"))
          ? submitter
          : form.querySelector("[data-resend]");

        var buttons = form.querySelectorAll("button");
        buttons.forEach(function (button) {
          button.disabled = true;
        });

        postForm(form, submitter)
          .done(function (payload, _textStatus, xhr) {
            if (!payload || typeof payload !== "object") {
              if (xhr && xhr.responseURL) {
                safeNavigate(xhr.responseURL);
              }
              return;
            }
            if (payload.redirectUrl) {
              safeNavigate(payload.redirectUrl);
              return;
            }
            if (payload.completed) {
              showCompleted(form, payload.message);
              return;
            }
            if (payload.statusMessage) {
              showStatus(form, payload.statusMessage);
            }
            var revealTarget = submitter ? submitter.getAttribute("data-reveal-target") : null;
            if (revealTarget) {
              var section = document.getElementById(revealTarget);
              if (section) {
                section.hidden = false;
              }
            }
            if (typeof payload.retryAfterSeconds === "number") {
              startResendTimer(resendTarget, payload.retryAfterSeconds);
            }
          })
          .fail(function (xhr) {
            var payload = xhr.responseJSON;
            if (payload) {
              applyErrors(form, payload);
              if (typeof payload.retryAfterSeconds === "number") {
                startResendTimer(resendTarget, payload.retryAfterSeconds);
              }
              return;
            }
            setFormError(form, "Refresh the page and try again.");
          })
          .always(function () {
            buttons.forEach(function (button) {
              if (button.hasAttribute("data-resend")) {
                var waitLeft = parseInt(button.getAttribute("data-resend-remaining") || "0", 10);
                button.disabled = waitLeft > 0;
              } else {
                button.disabled = false;
              }
            });
          });
      });
    });
  }

  function bindAccountTypeTabs() {
    document.querySelectorAll("[data-account-type-tabs]").forEach(function (group) {
      var field = group.closest(".bp-field") || group.parentElement;
      var hint = field ? field.querySelector("[data-account-type-hint]") : null;
      var radios = group.querySelectorAll('input[name="Input.AccountType"]');

      function apply() {
        var selected = group.querySelector('input[name="Input.AccountType"]:checked');
        var type = selected ? selected.value : "Reader";
        if (hint) {
          hint.textContent = type === "Author"
            ? "Author accounts confirm the email, then wait for admin review."
            : "Readers can sign in after the email is confirmed.";
        }
      }

      radios.forEach(function (radio) {
        radio.addEventListener("change", apply);
      });
      apply();
    });
  }

  function bindTabs() {
    document.querySelectorAll("[data-tab-group]").forEach(function (group) {
      var tabs = group.querySelectorAll("[data-tab-target]");
      tabs.forEach(function (tab) {
        tab.addEventListener("click", function () {
          var targetId = tab.getAttribute("data-tab-target");
          tabs.forEach(function (item) {
            var selected = item === tab;
            item.setAttribute("aria-selected", selected ? "true" : "false");
          });
          group.querySelectorAll("[data-tab-panel]").forEach(function (panel) {
            panel.hidden = panel.id !== targetId;
          });
        });
      });
    });
  }

  document.querySelectorAll("[data-password-toggle]").forEach(function (toggle) {
    var inputId = toggle.getAttribute("aria-controls");
    var input = inputId ? document.getElementById(inputId) : null;
    if (!input) {
      return;
    }

    toggle.addEventListener("click", function () {
      var reveal = input.type === "password";
      input.type = reveal ? "text" : "password";
      toggle.setAttribute("aria-label", reveal ? "Hide password" : "Show password");
      toggle.querySelectorAll("[data-eye]").forEach(function (icon) {
        var isOpenIcon = icon.getAttribute("data-eye") === "open";
        icon.classList.toggle("bp-hidden", reveal ? isOpenIcon : !isOpenIcon);
      });
    });
  });

  bindTabs();
  bindAccountTypeTabs();

  if ($ && $.ajax) {
    bindForms();
    document.querySelectorAll("[data-resend]").forEach(function (resend) {
      var wait = parseInt(resend.getAttribute("data-resend-wait") || "0", 10);
      if (wait > 0) {
        startResendTimer(resend, wait);
      }
    });
  }
})(window.jQuery);
