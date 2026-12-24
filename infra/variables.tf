variable "subscription_id" {
  type        = string
  description = "Azure subscription ID"
}

variable "location" {
  type    = string
  default = "southeastasia"
}

variable "environment" {
  type    = string
  default = "dev"
}

variable "image" {
  type        = string
  description = "Container image to deploy, referenced by digest"
}

variable "api_key" {
  type        = string
  sensitive   = true
  description = "API key that clients must send in the X-Api-Key header"
}