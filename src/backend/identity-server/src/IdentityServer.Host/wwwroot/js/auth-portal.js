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

  function setFormError(form, message) {
    var node = form.querySelector("[data-form-error]") || form.parentElement.querySelector("[data-form-error]");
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

  function requiredMessage(input) {
    var label = input.id ? formLabel(input) : "";
    if (input.name === "Input.Username") {
      return "Enter your username.";
    }
    if (input.name === "Input.Password") {
      return "Enter your password.";
    }
    if (input.name === "Input.ConfirmPassword") {
      return "Confirm your password.";
    }
    if (input.name === "Input.Email") {
      return "Enter your email address.";
    }
    if (input.name === "Input.Code") {
      return "Enter the verification code.";
    }
    if (input.name === "Input.Name") {
      return "Enter your full name.";
    }
    return label ? "Enter " + label.toLowerCase() + "." : "This field is required.";
  }

  function formLabel(input) {
    var label = input.form ? input.form.querySelector('label[for="' + input.id + '"]') : null;
    return label ? label.textContent.trim() : "";
  }

  function validateForm(form) {
    var valid = true;
    form.querySelectorAll("input, textarea, select").forEach(function (input) {
      if (!input.name || input.type === "hidden" || input.disabled) {
        return;
      }
      var value = (input.value || "").trim();
      var isRequired = input.required || input.hasAttribute("data-val-required");
      if (isRequired && !value) {
        setFieldError(form, input.name, requiredMessage(input));
        valid = false;
        return;
      }
      if (input.name === "Input.Email" && value && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
        setFieldError(form, input.name, "Enter a valid email address.");
        valid = false;
      }
      if (input.name === "Input.Password" && input.autocomplete === "new-password" && value && value.length < 8) {
        setFieldError(form, input.name, "Use at least 8 characters.");
        valid = false;
      }
    });

    var password = form.querySelector('[name="Input.Password"]');
    var confirm = form.querySelector('[name="Input.ConfirmPassword"]');
    if (password && confirm && confirm.value && password.value !== confirm.value) {
      setFieldError(form, "Input.ConfirmPassword", "Passwords do not match.");
      valid = false;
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
    Object.keys(errors).forEach(function (key) {
      var messages = errors[key] || [];
      setFieldError(form, key, messages[0] || "");
    });
    var formErrors = payload && payload.formErrors ? payload.formErrors : [];
    if (formErrors.length) {
      setFormError(form, formErrors.join(" "));
    }
  }

  function showCompleted(form, message) {
    var card = form.closest(".bp-auth-card") || form.parentElement;
    var success = card ? card.querySelector("[data-auth-success]") : null;
    if (success) {
      success.hidden = false;
      var text = success.querySelector("[data-auth-success-text]");
      if (text) {
        text.textContent = message || "";
      }
    }
    form.hidden = true;
  }

  function showStatus(form, message) {
    var card = form.closest(".bp-auth-card") || form.parentElement;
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
    var remaining = Math.max(0, seconds | 0);
    var status = button.parentElement ? button.parentElement.querySelector("[data-resend-status]") : null;

    function render() {
      if (remaining <= 0) {
        button.disabled = false;
        button.textContent = "Resend code";
        if (status) {
          status.hidden = true;
          status.textContent = "";
        }
        return;
      }
      button.disabled = true;
      button.textContent = "Resend code in " + remaining + "s";
      if (status) {
        status.hidden = false;
        status.textContent = "You can request another code in " + remaining + " seconds.";
      }
      remaining -= 1;
      window.setTimeout(render, 1000);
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
      if (!form.querySelector("[data-field-error], [data-auth-success], [data-resend]")) {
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
        if (!isResend && !validateForm(form)) {
          return;
        }
        if (isResend && submitter.disabled) {
          return;
        }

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
            if (payload && payload.completed) {
              showCompleted(form, payload.message);
              return;
            }
            if (payload && payload.statusMessage) {
              showStatus(form, payload.statusMessage);
            }
            if (payload && typeof payload.retryAfterSeconds === "number") {
              startResendTimer(form.querySelector("[data-resend]"), payload.retryAfterSeconds);
            }
          })
          .fail(function (xhr) {
            var payload = xhr.responseJSON;
            if (payload) {
              applyErrors(form, payload);
              if (typeof payload.retryAfterSeconds === "number") {
                startResendTimer(form.querySelector("[data-resend]"), payload.retryAfterSeconds);
              }
              return;
            }
            setFormError(form, "Refresh the page and try again.");
          })
          .always(function () {
            buttons.forEach(function (button) {
              if (!button.hasAttribute("data-resend") || !button.disabled) {
                button.disabled = false;
              }
            });
            var resend = form.querySelector("[data-resend]");
            if (resend && resend.textContent.indexOf("Resend code in ") === 0) {
              resend.disabled = true;
            }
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

  if ($ && $.ajax) {
    bindForms();
    var resend = document.querySelector("[data-resend]");
    if (resend) {
      startResendTimer(resend, parseInt(resend.getAttribute("data-resend-wait") || "0", 10));
    }
  }
})(window.jQuery);
